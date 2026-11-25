using Payment.Api.Domain;

using Shouldly;

namespace Payment.UnitTests.Domain;

[TestClass]
public sealed class PaymentTests
{
    [TestMethod]
    public void Reopen_ShouldTakeTheNewSession_AndWaitForPaymentAgain()
    {
        // Arrange
        var payment = new Api.Domain.Payment(Guid.NewGuid(), "cs_1", "https://checkout.stripe.test/cs_1");
        payment.MarkFailed();

        // Act
        payment.Reopen("cs_2", "https://checkout.stripe.test/cs_2");

        // Assert
        payment.SessionId.ShouldBe("cs_2");
        payment.Url.ShouldBe("https://checkout.stripe.test/cs_2");
        payment.Status.ShouldBe(PaymentStatus.Pending);
        payment.MarkFailed().ShouldBeTrue();
    }

    [TestMethod]
    public void Reopen_ShouldRefuse_APaidPayment()
    {
        // Arrange
        var payment = new Api.Domain.Payment(Guid.NewGuid(), "cs_1", "https://checkout.stripe.test/cs_1");
        payment.MarkPaid("pi_1");

        // Act
        var reopen = () => payment.Reopen("cs_2", "https://checkout.stripe.test/cs_2");

        // Assert
        reopen.ShouldThrow<InvalidOperationException>();
        payment.SessionId.ShouldBe("cs_1");
    }
}
