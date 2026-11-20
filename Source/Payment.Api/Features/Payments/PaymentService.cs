using MassTransit;

using Microsoft.Extensions.Options;

using Shared.Contracts;

using Stripe;
using Stripe.Checkout;

namespace Payment.Api.Features.Payments;

public interface IPaymentService
{
    // Opens a Stripe Checkout session for the order, or returns the one already opened. Returns its URL.
    public Task<string> CreateSessionAsync(CreatePaymentSession request, CancellationToken cancellationToken);

    // Stripe's call when a session is paid, expires or its delayed payment fails. Publishes PaymentCompleted or
    // PaymentFailed for the saga. Returns false when the signature doesn't prove the call came from Stripe.
    public Task<bool> HandleWebhookAsync(string json, string? signature, CancellationToken cancellationToken);
}

public sealed class PaymentService(
    PaymentDbContext db,
    SessionService sessionService,
    IPublishEndpoint publishEndpoint,
    IOptions<StripeOptions> stripeOptions,
    TimeProvider timeProvider,
    ILogger<PaymentService> logger
) : IPaymentService
{
    // The shortest Stripe allows. The order's stock stays reserved until then.
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);

    // Sent when a Checkout payment goes through; methods that confirm later (e.g. direct debit) send the second one.
    private static readonly string[] PaidEvents = [EventTypes.CheckoutSessionCompleted, EventTypes.CheckoutSessionAsyncPaymentSucceeded];

    private static readonly string[] FailedEvents = [EventTypes.CheckoutSessionExpired, EventTypes.CheckoutSessionAsyncPaymentFailed];

    public async Task<string> CreateSessionAsync(CreatePaymentSession request, CancellationToken cancellationToken)
    {
        if (await db.Payments.FindAsync([request.OrderId], cancellationToken) is { } existing)
        {
            return existing.Url;
        }

        var options = stripeOptions.Value;
        var orderUrl = $"{options.ClientUrl}/order/{request.OrderId}";

        var session = await sessionService.CreateAsync(
            new SessionCreateOptions
            {
                // Ties the session to the order; checked again when Stripe calls the webhook.
                ClientReferenceId = request.OrderId.ToString(),
                CustomerEmail = request.CustomerEmail,
                Mode = "payment",
                ExpiresAt = timeProvider.GetUtcNow().Add(SessionLifetime).UtcDateTime,
                SuccessUrl = $"{orderUrl}?payment=success",
                CancelUrl = $"{orderUrl}?payment=cancelled",
                LineItems =
                [
                    new SessionLineItemOptions
                    {
                        PriceData = new SessionLineItemPriceDataOptions
                        {
                            UnitAmountDecimal = request.Amount * 100,
                            Currency = options.Currency,
                            ProductData = new SessionLineItemPriceDataProductDataOptions { Name = $"Order {request.OrderId}" }
                        },
                        Quantity = 1
                    }
                ]
            },
            // A retry after a crash gets the same session back from Stripe instead of a second one.
            new RequestOptions { IdempotencyKey = $"checkout-session-{request.OrderId}" },
            cancellationToken
        );

        db.Payments.Add(new Domain.Payment(request.OrderId, session.Id, session.Url));
        await db.SaveChangesAsync(cancellationToken);

        return session.Url;
    }

    public async Task<bool> HandleWebhookAsync(string json, string? signature, CancellationToken cancellationToken)
    {
        if (ParseSignedEvent(json, signature) is not { } stripeEvent)
        {
            return false;
        }

        // Other events, and sessions not opened by this service, are acknowledged so Stripe doesn't keep retrying them.
        if (stripeEvent.Data.Object is not Session session || !Guid.TryParse(session.ClientReferenceId, out var orderId))
        {
            return true;
        }

        var payment = await db.Payments.FindAsync([orderId], cancellationToken);

        if (payment is null || payment.SessionId != session.Id)
        {
            logger.LogWarning("Stripe session {SessionId} does not match a payment of order {OrderId}", session.Id, orderId);

            return true;
        }

        // Published to the outbox and saved with the payment below, so the saga hears about it exactly once.
        if (PaidEvents.Contains(stripeEvent.Type) && session is { Status: "complete", PaymentStatus: "paid" })
        {
            if (payment.MarkPaid(session.PaymentIntentId))
            {
                await publishEndpoint.Publish(new PaymentCompleted(orderId, session.PaymentIntentId), cancellationToken);
            }
        }
        else if (FailedEvents.Contains(stripeEvent.Type) && payment.MarkFailed())
        {
            await publishEndpoint.Publish(new PaymentFailed(orderId, stripeEvent.Type), cancellationToken);
        }

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    // The signature proves the call came from Stripe. The API version check is off because only a few long-stable
    // session fields are read, so the endpoint's API version in the Stripe Dashboard doesn't have to match Stripe.net's.
    private Stripe.Event? ParseSignedEvent(string json, string? signature)
    {
        var secret = stripeOptions.Value.WebhookSecret;

        if (string.IsNullOrEmpty(secret))
        {
            logger.LogError("Stripe webhook rejected: Stripe:WebhookSecret is not configured");

            return null;
        }

        try
        {
            return EventUtility.ConstructEvent(json, signature ?? "", secret, throwOnApiVersionMismatch: false);
        }
        catch (StripeException e)
        {
            logger.LogWarning("Stripe webhook rejected: {Reason}", e.Message);

            return null;
        }
    }
}
