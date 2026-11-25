using MassTransit;

using Microsoft.Extensions.Options;

using Moq;

using Order.Api;
using Order.Api.Features.Emails;
using Order.Api.Features.Manage;

using Shared.Contracts;
using Shared.Web.Email;

using Shouldly;

using static Order.UnitTests.TestData;

namespace Order.UnitTests.Features.Emails;

[TestClass]
public sealed class OrderEmailsTests
{
    private readonly OrderDbContext db = NewDb();
    private readonly Mock<IEmailSender> sender = new ();
    private readonly List<EmailMessage> sent = [];
    private OrderEmailOptions copies = new () { Cc = ["owner@shop.test"], Bcc = ["archive@shop.test"], ReplyTo = "owner@shop.test" };

    [TestInitialize]
    public void SetUp() =>
        sender.Setup(s => s.SendAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Callback<EmailMessage, CancellationToken>((message, _) => sent.Add(message))
            .Returns(Task.CompletedTask);

    [TestMethod]
    public async Task SendThankYouAsync_ShouldEmailCustomer_CopyingTheShop()
    {
        // Arrange
        var order = await AddOrderAsync();

        // Act
        await Sut().SendThankYouAsync(order, CancellationToken.None);

        // Assert
        var email = sent.ShouldHaveSingleItem();
        email.To.ShouldBe("a@shop.test");
        email.Subject.ShouldBe("Ann, thank you for your order 1042");
        email.LogSubject.ShouldBe("Thank you for your order 1042");
        email.Cc.ShouldBe(["owner@shop.test"]);
        email.Bcc.ShouldBe(["archive@shop.test"]);
        email.ReplyTo.ShouldBe("owner@shop.test");
        email.Html.ShouldContain("1 × Cable");
        email.Html.ShouldContain("$25.00");
        email.Html.ShouldContain($"https://store.test/order/{order.Id}");
    }

    [TestMethod]
    public async Task SendPaymentReceivedAsync_ShouldConfirmPayment()
    {
        // Arrange
        var order = await AddOrderAsync();

        // Act
        await Sut().SendPaymentReceivedAsync(order, CancellationToken.None);

        // Assert
        var email = sent.ShouldHaveSingleItem();
        email.Subject.ShouldBe("Payment confirmation for order 1042");
        email.LogSubject.ShouldBeNull();
        email.Html.ShouldContain("We have received your payment");
        email.Cc.ShouldBe(["owner@shop.test"]);
    }

    [TestMethod]
    public async Task SendShippedAsync_ShouldLinkTheTrackingPage()
    {
        // Arrange
        var order = await AddOrderAsync();
        order.Ship("33 ABC", DateTime.UtcNow);

        // Act
        await Sut().SendShippedAsync(order, CancellationToken.None);

        // Assert
        var email = sent.ShouldHaveSingleItem();
        email.Subject.ShouldBe("Your order 1042 is on its way");
        email.Html.ShouldContain("https://auspost.com.au/mypost/track/details/33%20ABC");
        email.Html.ShouldContain("<b>33 ABC</b>");
    }

    [TestMethod]
    public async Task Emails_ShouldNotCopyAnyone_WhenNoCopiesAreConfigured()
    {
        // Arrange
        copies = new OrderEmailOptions();
        var order = await AddOrderAsync();

        // Act
        await Sut().SendThankYouAsync(order, CancellationToken.None);

        // Assert
        var email = sent.ShouldHaveSingleItem();
        email.Cc.ShouldBeEmpty();
        email.Bcc.ShouldBeEmpty();
        email.ReplyTo.ShouldBeNull();
    }

    [TestMethod]
    public async Task Emails_ShouldEncodeWhatTheCustomerTyped()
    {
        // Arrange
        var order = await AddOrderAsync("<script>x</script>");

        // Act
        await Sut().SendThankYouAsync(order, CancellationToken.None);

        // Assert
        var email = sent.ShouldHaveSingleItem();
        email.Html.ShouldNotContain("<script>");
        email.Html.ShouldContain("&lt;script&gt;");
    }

    [TestMethod]
    public void TrackingUrl_ShouldEscapeTrackingNumber()
    {
        // Arrange
        const string trackingNumber = "33 A/B";

        // Act
        var url = OrderEmails.TrackingUrl(trackingNumber);

        // Assert
        url.ShouldBe("https://auspost.com.au/mypost/track/details/33%20A%2FB");
    }

    [TestMethod]
    public async Task Consumers_ShouldSendTheirEmail_ForTheSavedOrder()
    {
        // Arrange
        var order = await AddOrderAsync();
        order.Ship("33ABC", DateTime.UtcNow);
        await db.SaveChangesAsync();
        var emails = Sut();

        // Act
        await new OrderSubmittedEmailConsumer(db, emails).Consume(Context(new OrderSubmitted(order.Id, "a@shop.test", order.Total, [])));
        await new OrderPaidEmailConsumer(db, emails).Consume(Context(new OrderPaid(order.Id)));
        await new OrderShippedEmailConsumer(db, emails).Consume(Context(new OrderShipped(order.Id)));

        // Assert
        sent.Select(email => email.Subject).ShouldBe([
            "Ann, thank you for your order 1042",
            "Payment confirmation for order 1042",
            "Your order 1042 is on its way"
        ]);
    }

    [TestMethod]
    public async Task Consumers_ShouldSendNothing_ForUnknownOrder()
    {
        // Arrange
        var unknown = Guid.NewGuid();

        // Act
        await new OrderPaidEmailConsumer(db, Sut()).Consume(Context(new OrderPaid(unknown)));

        // Assert
        sent.ShouldBeEmpty();
    }

    private OrderEmails Sut() =>
        new (sender.Object, Options.Create(new EmailOptions { ClientUrl = "https://store.test/" }), Options.Create(copies));

    private async Task<Api.Domain.Order> AddOrderAsync(string firstName = "Ann")
    {
        var order = NewOrder(firstName);
        db.Orders.Add(order);
        // PostgreSQL numbers orders; the in-memory database doesn't.
        db.Entry(order).Property(o => o.OrderNumber).CurrentValue = 1042;
        await db.SaveChangesAsync();

        return order;
    }

    private static ConsumeContext<T> Context<T>(T message) where T : class =>
        Mock.Of<ConsumeContext<T>>(context => context.Message == message && context.CancellationToken == CancellationToken.None);
}
