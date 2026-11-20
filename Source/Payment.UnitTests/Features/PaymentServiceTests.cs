using MassTransit;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

using Moq;

using Payment.Api;
using Payment.Api.Domain;
using Payment.Api.Features.Payments;

using Shared.Contracts;

using Shouldly;

using Stripe;
using Stripe.Checkout;

namespace Payment.UnitTests.Features;

[TestClass]
public sealed class PaymentServiceTests
{
    private readonly Guid orderId = Guid.NewGuid();
    private readonly PaymentDbContext db = new (new DbContextOptionsBuilder<PaymentDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly Mock<SessionService> sessionService = new ();
    private readonly Mock<IPublishEndpoint> publishEndpoint = new ();

    private PaymentService NewService(string? webhookSecret = StripeWebhook.Secret) =>
        new (
            db,
            sessionService.Object,
            publishEndpoint.Object,
            Options.Create(new StripeOptions { SecretKey = "sk", WebhookSecret = webhookSecret, ClientUrl = "https://shop.test" }),
            TimeProvider.System,
            NullLogger<PaymentService>.Instance
        );

    private Task<bool> ReceiveAsync(string json) => NewService().HandleWebhookAsync(json, StripeWebhook.Sign(json), CancellationToken.None);

    private async Task GivenPendingPaymentAsync(string sessionId = "cs_1")
    {
        db.Payments.Add(new Api.Domain.Payment(orderId, sessionId, "https://checkout.stripe.test/cs_1"));
        await db.SaveChangesAsync();
    }

    private Task<Api.Domain.Payment> PaymentAsync() => db.Payments.AsNoTracking().SingleAsync();

    [TestMethod]
    public async Task CreateSessionAsync_ShouldOpenExpiringSessionForOrder_AndSaveIt()
    {
        // Arrange
        SessionCreateOptions? sent = null;
        RequestOptions? requestOptions = null;
        sessionService.Setup(s => s.CreateAsync(It.IsAny<SessionCreateOptions>(), It.IsAny<RequestOptions>(), It.IsAny<CancellationToken>()))
            .Callback<SessionCreateOptions, RequestOptions, CancellationToken>((options, request, _) => (sent, requestOptions) = (options, request))
            .ReturnsAsync(new Session { Id = "cs_1", Url = "https://checkout.stripe.test/cs_1" });

        // Act
        var url = await NewService().CreateSessionAsync(new CreatePaymentSession(orderId, "a@shop.test", 62.5m), CancellationToken.None);

        // Assert
        url.ShouldBe("https://checkout.stripe.test/cs_1");
        sent.ShouldNotBeNull();
        sent.ClientReferenceId.ShouldBe(orderId.ToString());
        sent.CustomerEmail.ShouldBe("a@shop.test");
        sent.LineItems.Single().PriceData.UnitAmountDecimal.ShouldBe(6250m);
        sent.LineItems.Single().PriceData.Currency.ShouldBe("aud");
        sent.SuccessUrl.ShouldBe($"https://shop.test/order/{orderId}?payment=success");
        sent.ExpiresAt.ShouldNotBeNull();
        sent.ExpiresAt.Value.ShouldBe(DateTime.UtcNow.Add(PaymentService.SessionLifetime), TimeSpan.FromMinutes(1));
        requestOptions!.IdempotencyKey.ShouldBe($"checkout-session-{orderId}");
        (await PaymentAsync()).ShouldSatisfyAllConditions(
            p => p.SessionId.ShouldBe("cs_1"),
            p => p.Status.ShouldBe(PaymentStatus.Pending)
        );
    }

    [TestMethod]
    public async Task CreateSessionAsync_ShouldReturnExistingSession_WithoutCallingStripe()
    {
        // Arrange
        await GivenPendingPaymentAsync();

        // Act
        var url = await NewService().CreateSessionAsync(new CreatePaymentSession(orderId, "a@shop.test", 10m), CancellationToken.None);

        // Assert
        url.ShouldBe("https://checkout.stripe.test/cs_1");
        sessionService.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow("checkout.session.completed")]
    [DataRow("checkout.session.async_payment_succeeded")]
    public async Task HandleWebhookAsync_ShouldPublishPaymentCompleted_ForPaidSession(string type)
    {
        // Arrange
        await GivenPendingPaymentAsync();

        // Act
        var accepted = await ReceiveAsync(StripeWebhook.CheckoutEvent(orderId, type));

        // Assert
        accepted.ShouldBeTrue();
        (await PaymentAsync()).ShouldSatisfyAllConditions(
            p => p.Status.ShouldBe(PaymentStatus.Paid),
            p => p.PaymentIntentId.ShouldBe("pi_1")
        );
        publishEndpoint.Verify(p => p.Publish(new PaymentCompleted(orderId, "pi_1"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task HandleWebhookAsync_ShouldPublishOnce_WhenStripeRedeliversEvent()
    {
        // Arrange
        await GivenPendingPaymentAsync();
        await ReceiveAsync(StripeWebhook.CheckoutEvent(orderId));

        // Act
        var accepted = await ReceiveAsync(StripeWebhook.CheckoutEvent(orderId));

        // Assert
        accepted.ShouldBeTrue();
        publishEndpoint.Verify(p => p.Publish(It.IsAny<PaymentCompleted>(), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    [DataRow("checkout.session.expired", "expired")]
    [DataRow("checkout.session.async_payment_failed", "complete")]
    public async Task HandleWebhookAsync_ShouldPublishPaymentFailed_ForExpiredOrFailedSession(string type, string status)
    {
        // Arrange
        await GivenPendingPaymentAsync();

        // Act
        await ReceiveAsync(StripeWebhook.CheckoutEvent(orderId, type, status, "unpaid"));

        // Assert
        (await PaymentAsync()).Status.ShouldBe(PaymentStatus.Failed);
        publishEndpoint.Verify(p => p.Publish(new PaymentFailed(orderId, type), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task HandleWebhookAsync_ShouldIgnore_CompletedSessionNotYetPaid()
    {
        // Arrange
        await GivenPendingPaymentAsync();

        // Act
        await ReceiveAsync(StripeWebhook.CheckoutEvent(orderId, paymentStatus: "unpaid"));

        // Assert
        (await PaymentAsync()).Status.ShouldBe(PaymentStatus.Pending);
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task HandleWebhookAsync_ShouldAcknowledge_SessionOfUnknownOrder()
    {
        // Arrange
        await GivenPendingPaymentAsync(sessionId: "cs_other");

        // Act
        var accepted = await ReceiveAsync(StripeWebhook.CheckoutEvent(orderId, sessionId: "cs_1"));

        // Assert
        accepted.ShouldBeTrue();
        (await PaymentAsync()).Status.ShouldBe(PaymentStatus.Pending);
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task HandleWebhookAsync_ShouldReject_WrongSignature()
    {
        // Arrange
        await GivenPendingPaymentAsync();
        var json = StripeWebhook.CheckoutEvent(orderId);
        var sut = NewService();

        // Act
        bool[] results =
        [
            await sut.HandleWebhookAsync(json, StripeWebhook.Sign(json, "whsec_other"), CancellationToken.None),
            await sut.HandleWebhookAsync(json, null, CancellationToken.None),
            await sut.HandleWebhookAsync(json.Replace("pi_1", "pi_2"), StripeWebhook.Sign(json), CancellationToken.None)
        ];

        // Assert
        results.ShouldAllBe(accepted => !accepted);
        (await PaymentAsync()).Status.ShouldBe(PaymentStatus.Pending);
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public async Task HandleWebhookAsync_ShouldReject_WhenSecretIsNotConfigured(string? secret)
    {
        // Arrange
        var json = StripeWebhook.CheckoutEvent(orderId);

        // Act
        var accepted = await NewService(secret).HandleWebhookAsync(json, StripeWebhook.Sign(json), CancellationToken.None);

        // Assert
        accepted.ShouldBeFalse();
        publishEndpoint.VerifyNoOtherCalls();
    }
}
