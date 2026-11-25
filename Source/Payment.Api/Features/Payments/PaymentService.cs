using MassTransit;

using Microsoft.Extensions.Options;

using Shared.Contracts;
using Shared.Observability;

using Stripe;
using Stripe.Checkout;

namespace Payment.Api.Features.Payments;

public interface IPaymentService
{
    // The customer chose to pay by card. Returns the URL of the order's session that is still open, or of a new one when
    // the last ended unpaid. attemptId identifies the click: a retry of it gets the same session from Stripe, a later
    // click a new one. Null when the order turns out to be paid already (PaymentCompleted is published instead).
    public Task<string?> CreateSessionAsync(CreatePaymentSession request, Guid attemptId, CancellationToken cancellationToken);

    // Closes the order's Stripe session so it can't be paid (the shop cancelled the order, or marked it paid by bank
    // transfer) and publishes PaymentFailed for the saga, also when the customer never chose card. When Stripe says the
    // customer already paid, records that and publishes PaymentCompleted instead. Does nothing for a settled payment or
    // a delayed payment still processing.
    public Task CancelSessionAsync(Guid orderId, CancellationToken cancellationToken);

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
    // The shortest Stripe allows. An expired session leaves the order waiting; the customer can open another.
    public static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(30);

    // Sent when a Checkout payment goes through; methods that confirm later (e.g. direct debit) send the second one.
    private static readonly string[] PaidEvents = [EventTypes.CheckoutSessionCompleted, EventTypes.CheckoutSessionAsyncPaymentSucceeded];

    private static readonly string[] FailedEvents = [EventTypes.CheckoutSessionExpired, EventTypes.CheckoutSessionAsyncPaymentFailed];

    public async Task<string?> CreateSessionAsync(CreatePaymentSession request, Guid attemptId, CancellationToken cancellationToken)
    {
        var existing = await db.Payments.FindAsync([request.OrderId], cancellationToken);

        switch (existing?.Status)
        {
            case Domain.PaymentStatus.Paid:
                return null;
            case Domain.PaymentStatus.Pending when existing.CreatedOn > timeProvider.GetUtcNow().UtcDateTime - SessionLifetime:
                logger.LogInformation("Card payment: reusing the open Stripe session {SessionId}", existing.SessionId);

                return existing.Url;
            case Domain.PaymentStatus.Pending:
                // Past its expiry, yet its webhook never came (e.g. missed while the endpoint was down): ask Stripe.
                var old = await sessionService.GetAsync(existing.SessionId, cancellationToken: cancellationToken);

                if (old.Status == "complete")
                {
                    // Paid, or a delayed payment still processing, which its own webhook settles.
                    return old.PaymentStatus == "paid" ? await SettlePaidAsync(existing, old, cancellationToken) : null;
                }

                if (old.Status == "open")
                {
                    return existing.Url;
                }

                break;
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
            // A retry of the same click gets the same session back from Stripe instead of a second one.
            new RequestOptions { IdempotencyKey = $"checkout-session-{request.OrderId}-{attemptId}" },
            cancellationToken
        );

        if (existing is null)
        {
            db.Payments.Add(new Domain.Payment(request.OrderId, session.Id, session.Url));
        }
        else
        {
            existing.Reopen(session.Id, session.Url);
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Card payment: Stripe session {SessionId} opened for {Amount}", session.Id, request.Amount);

        return session.Url;
    }

    public async Task CancelSessionAsync(Guid orderId, CancellationToken cancellationToken)
    {
        var payment = await db.Payments.FindAsync([orderId], cancellationToken);

        if (payment is null)
        {
            // The customer never chose card; the saga still waits for an answer.
            await publishEndpoint.Publish(new PaymentFailed(orderId, "no session"), cancellationToken);

            return;
        }

        if (payment.Status != Domain.PaymentStatus.Pending)
        {
            return;
        }

        try
        {
            await sessionService.ExpireAsync(payment.SessionId, cancellationToken: cancellationToken);
        }
        catch (StripeException)
        {
            // Only an open session can be expired. A completed one was paid; an expired one is already closed.
            var session = await sessionService.GetAsync(payment.SessionId, cancellationToken: cancellationToken);

            if (session is { Status: "complete", PaymentStatus: "paid" })
            {
                // The customer paid: the order stands.
                await SettlePaidAsync(payment, session, cancellationToken);

                return;
            }

            // Completed with a delayed payment method still processing: its own webhook settles it either way.
            if (session.Status == "complete")
            {
                return;
            }

            if (session.Status != "expired")
            {
                throw;
            }
        }

        // Saved with the payment through the outbox. Stripe's later checkout.session.expired webhook changes nothing.
        logger.LogInformation("Card payment: Stripe session {SessionId} closed", payment.SessionId);
        payment.MarkFailed();
        await publishEndpoint.Publish(new PaymentFailed(orderId, "cancelled"), cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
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

        using var scope = logger.BeginCorrelationScope(orderId);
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
                logger.LogInformation("Card payment received: Stripe {EventType}, payment {PaymentIntentId}", stripeEvent.Type, session.PaymentIntentId);
            }
        }
        else if (FailedEvents.Contains(stripeEvent.Type) && payment.MarkFailed())
        {
            await publishEndpoint.Publish(new PaymentFailed(orderId, stripeEvent.Type), cancellationToken);
            logger.LogInformation("Card payment ended unpaid: Stripe {EventType}", stripeEvent.Type);
        }

        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    // Settles a session Stripe says was paid, as its webhook would; that webhook may never come (e.g. missed while the
    // endpoint was down), and if it does the payment is already settled. Returns null, as there is nothing to pay.
    private async Task<string?> SettlePaidAsync(Domain.Payment payment, Session session, CancellationToken cancellationToken)
    {
        if (payment.MarkPaid(session.PaymentIntentId))
        {
            await publishEndpoint.Publish(new PaymentCompleted(payment.OrderId, session.PaymentIntentId), cancellationToken);
            logger.LogInformation("Card payment found paid at Stripe, its webhook missed: payment {PaymentIntentId}", session.PaymentIntentId);
        }

        await db.SaveChangesAsync(cancellationToken);

        return null;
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
