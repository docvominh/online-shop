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
    private readonly Guid attemptId = Guid.NewGuid();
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
        var url = await NewService().CreateSessionAsync(new CreatePaymentSession(orderId, "a@shop.test", 62.5m), attemptId, CancellationToken.None);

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
        requestOptions!.IdempotencyKey.ShouldBe($"checkout-session-{orderId}-{attemptId}");
        (await PaymentAsync()).ShouldSatisfyAllConditions(
            p => p.SessionId.ShouldBe("cs_1"),
            p => p.Status.ShouldBe(PaymentStatus.Pending)
        );
    }

    [TestMethod]
    public async Task CreateSessionAsync_ShouldReuseASessionStillOpen_WithoutCallingStripe()
    {
        // Arrange
        await GivenPendingPaymentAsync();

        // Act
        var url = await CreateSessionAsync();

        // Assert
        url.ShouldBe("https://checkout.stripe.test/cs_1");
        sessionService.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task CreateSessionAsync_ShouldReopenThePayment_WithANewSession_AfterTheLastEndedUnpaid()
    {
        // Arrange
        var payment = new Api.Domain.Payment(orderId, "cs_1", "https://checkout.stripe.test/cs_1");
        payment.MarkFailed();
        db.Payments.Add(payment);
        await db.SaveChangesAsync();
        GivenStripeCreates("cs_2");

        // Act
        var url = await CreateSessionAsync();

        // Assert
        url.ShouldBe("https://checkout.stripe.test/cs_2");
        (await PaymentAsync()).ShouldSatisfyAllConditions(
            p => p.SessionId.ShouldBe("cs_2"),
            p => p.Status.ShouldBe(PaymentStatus.Pending)
        );
    }

    [TestMethod]
    public async Task CreateSessionAsync_ShouldReopen_WhenAnOldPendingSessionHasExpired()
    {
        // Arrange
        await GivenStalePendingPaymentAsync();
        GivenStripeHas("cs_1", "expired", "unpaid");
        GivenStripeCreates("cs_2");

        // Act
        var url = await CreateSessionAsync();

        // Assert
        url.ShouldBe("https://checkout.stripe.test/cs_2");
        (await PaymentAsync()).SessionId.ShouldBe("cs_2");
    }

    [TestMethod]
    public async Task CreateSessionAsync_ShouldSettleAnOldSessionThatWasPaid_InsteadOfOpeningAnother()
    {
        // Arrange
        await GivenStalePendingPaymentAsync();
        GivenStripeHas("cs_1", "complete", "paid");

        // Act
        var url = await CreateSessionAsync();

        // Assert
        url.ShouldBeNull();
        (await PaymentAsync()).Status.ShouldBe(PaymentStatus.Paid);
        publishEndpoint.Verify(p => p.Publish(new PaymentCompleted(orderId, "pi_1"), It.IsAny<CancellationToken>()), Times.Once);
        sessionService.Verify(
            s => s.CreateAsync(It.IsAny<SessionCreateOptions>(), It.IsAny<RequestOptions>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [TestMethod]
    public async Task CreateSessionAsync_ShouldReturnNothing_ForAPaidOrder()
    {
        // Arrange
        var payment = new Api.Domain.Payment(orderId, "cs_1", "https://checkout.stripe.test/cs_1");
        payment.MarkPaid("pi_1");
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        // Act
        var url = await CreateSessionAsync();

        // Assert
        url.ShouldBeNull();
        sessionService.VerifyNoOtherCalls();
        publishEndpoint.VerifyNoOtherCalls();
    }

    private Task<string?> CreateSessionAsync() =>
        NewService().CreateSessionAsync(new CreatePaymentSession(orderId, "a@shop.test", 10m), attemptId, CancellationToken.None);

    // Opened longer ago than a session lives, and no webhook since.
    private async Task GivenStalePendingPaymentAsync()
    {
        var payment = new Api.Domain.Payment(orderId, "cs_1", "https://checkout.stripe.test/cs_1");
        db.Payments.Add(payment);
        db.Entry(payment).Property(p => p.CreatedOn).CurrentValue = DateTime.UtcNow - PaymentService.SessionLifetime - TimeSpan.FromMinutes(1);
        await db.SaveChangesAsync();
    }

    private void GivenStripeCreates(string sessionId) =>
        sessionService.Setup(s => s.CreateAsync(It.IsAny<SessionCreateOptions>(), It.IsAny<RequestOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Session { Id = sessionId, Url = $"https://checkout.stripe.test/{sessionId}" });

    private void GivenStripeHas(string sessionId, string status, string paymentStatus) =>
        sessionService.Setup(s => s.GetAsync(sessionId, It.IsAny<SessionGetOptions>(), It.IsAny<RequestOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Session { Id = sessionId, Status = status, PaymentStatus = paymentStatus, PaymentIntentId = "pi_1" });

    [TestMethod]
    public async Task CancelSessionAsync_ShouldExpireTheSession_AndReportPaymentFailed()
    {
        // Arrange
        await GivenPendingPaymentAsync();
        sessionService.Setup(s => s.ExpireAsync("cs_1", It.IsAny<SessionExpireOptions>(), It.IsAny<RequestOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Session { Id = "cs_1", Status = "expired" });

        // Act
        await NewService().CancelSessionAsync(orderId, CancellationToken.None);

        // Assert
        (await PaymentAsync()).Status.ShouldBe(PaymentStatus.Failed);
        publishEndpoint.Verify(p => p.Publish(new PaymentFailed(orderId, "cancelled"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task CancelSessionAsync_ShouldReportPaymentFailed_WhenTheSessionHadAlreadyExpired()
    {
        // Arrange
        await GivenPendingPaymentAsync();
        GivenStripeCantExpire(sessionStatus: "expired");

        // Act
        await NewService().CancelSessionAsync(orderId, CancellationToken.None);

        // Assert
        (await PaymentAsync()).Status.ShouldBe(PaymentStatus.Failed);
        publishEndpoint.Verify(p => p.Publish(new PaymentFailed(orderId, "cancelled"), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task CancelSessionAsync_ShouldRecordThePayment_WhenTheCustomerAlreadyPaid()
    {
        // Arrange
        await GivenPendingPaymentAsync();
        GivenStripeCantExpire(sessionStatus: "complete", paymentStatus: "paid");

        // Act
        await NewService().CancelSessionAsync(orderId, CancellationToken.None);

        // Assert
        var payment = await PaymentAsync();
        payment.Status.ShouldBe(PaymentStatus.Paid);
        payment.PaymentIntentId.ShouldBe("pi_1");
        publishEndpoint.Verify(p => p.Publish(new PaymentCompleted(orderId, "pi_1"), It.IsAny<CancellationToken>()), Times.Once);
        publishEndpoint.Verify(p => p.Publish(It.IsAny<PaymentFailed>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [TestMethod]
    public async Task CancelSessionAsync_ShouldWait_ForADelayedPaymentStillProcessing()
    {
        // Arrange
        await GivenPendingPaymentAsync();
        GivenStripeCantExpire(sessionStatus: "complete", paymentStatus: "unpaid");

        // Act
        await NewService().CancelSessionAsync(orderId, CancellationToken.None);

        // Assert
        (await PaymentAsync()).Status.ShouldBe(PaymentStatus.Pending);
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task CancelSessionAsync_ShouldRethrow_WhenStripeFailsForAnOpenSession()
    {
        // Arrange
        await GivenPendingPaymentAsync();
        GivenStripeCantExpire(sessionStatus: "open");

        // Act
        var cancel = () => NewService().CancelSessionAsync(orderId, CancellationToken.None);

        // Assert
        await cancel.ShouldThrowAsync<StripeException>();
        (await PaymentAsync()).Status.ShouldBe(PaymentStatus.Pending);
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task CancelSessionAsync_ShouldDoNothing_ForASettledPayment(bool paid)
    {
        // Arrange
        var payment = new Api.Domain.Payment(orderId, "cs_1", "https://checkout.stripe.test/cs_1");
        _ = paid ? payment.MarkPaid("pi_1") : payment.MarkFailed();
        db.Payments.Add(payment);
        await db.SaveChangesAsync();

        // Act
        await NewService().CancelSessionAsync(orderId, CancellationToken.None);

        // Assert
        (await PaymentAsync()).Status.ShouldBe(paid ? PaymentStatus.Paid : PaymentStatus.Failed);
        sessionService.VerifyNoOtherCalls();
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task CancelSessionAsync_ShouldReportPaymentFailed_WhenTheCustomerNeverChoseCard()
    {
        // Arrange
        var noSession = Guid.NewGuid();

        // Act
        await NewService().CancelSessionAsync(noSession, CancellationToken.None);

        // Assert
        publishEndpoint.Verify(p => p.Publish(new PaymentFailed(noSession, "no session"), It.IsAny<CancellationToken>()), Times.Once);
        sessionService.VerifyNoOtherCalls();
    }

    private void GivenStripeCantExpire(string sessionStatus, string paymentStatus = "unpaid")
    {
        sessionService.Setup(s => s.ExpireAsync("cs_1", It.IsAny<SessionExpireOptions>(), It.IsAny<RequestOptions>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new StripeException("Only Checkout Sessions with a status in [\"open\"] can be expired."));
        sessionService.Setup(s => s.GetAsync("cs_1", It.IsAny<SessionGetOptions>(), It.IsAny<RequestOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new Session { Id = "cs_1", Status = sessionStatus, PaymentStatus = paymentStatus, PaymentIntentId = "pi_1" });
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
