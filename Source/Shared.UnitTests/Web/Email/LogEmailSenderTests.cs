using Shared.Web.Email;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Shouldly;

namespace Shared.UnitTests.Web.Email;

[TestClass]
public sealed class LogEmailSenderTests
{
    private const string Html = "Please reset your password by <a href='https://store.test/reset-password?code=abc'>clicking here</a>.";

    [TestMethod]
    public async Task SendAsync_ShouldLogThatTheEmailWasSent_WithTheAddressMasked()
    {
        // Arrange
        FakeLogger<LogEmailSender> logger = new ();
        LogEmailSender sender = new (logger);

        // Act
        await sender.SendAsync(new EmailMessage("jo@shop.test", "Reset Password", Html), CancellationToken.None);

        // Assert
        var information = logger.Collector.GetSnapshot().Single(record => record.Level == LogLevel.Information);
        information.Message.ShouldBe("Email 'Reset Password' sent to j***@shop.test, cc [], bcc [], reply-to (sender)");
    }

    [TestMethod]
    public async Task SendAsync_ShouldLogCopiesAndReplyTo_Masked()
    {
        // Arrange
        FakeLogger<LogEmailSender> logger = new ();
        LogEmailSender sender = new (logger);
        var message = new EmailMessage("jo@shop.test", "Order 1042", Html)
        {
            Cc = ["owner@shop.test", "sales@shop.test"], Bcc = ["archive@shop.test"], ReplyTo = "owner@shop.test"
        };

        // Act
        await sender.SendAsync(message, CancellationToken.None);

        // Assert
        var information = logger.Collector.GetSnapshot().Single(record => record.Level == LogLevel.Information);
        information.Message.ShouldBe(
            "Email 'Order 1042' sent to j***@shop.test, cc [o***@shop.test, s***@shop.test], bcc [a***@shop.test], reply-to o***@shop.test"
        );
    }

    [TestMethod]
    public async Task SendAsync_ShouldLogTheLink_OnlyAtDebug()
    {
        // Arrange
        FakeLogger<LogEmailSender> logger = new ();
        LogEmailSender sender = new (logger);

        // Act
        await sender.SendAsync(new EmailMessage("jo@shop.test", "Reset Password", Html), CancellationToken.None);

        // Assert
        var records = logger.Collector.GetSnapshot();
        records.Where(record => record.Level > LogLevel.Debug).ShouldAllBe(record => !record.Message.Contains("reset-password?code="));
        records.ShouldContain(record => record.Level == LogLevel.Debug && record.Message.Contains("reset-password?code=abc"));
    }

    [TestMethod]
    public async Task SendAsync_ShouldLogTheLogSubject_InsteadOfOneWithPersonalData()
    {
        // Arrange
        FakeLogger<LogEmailSender> logger = new ();
        LogEmailSender sender = new (logger);
        var message = new EmailMessage("ann.lee@example.com", "Ann, thank you for your order 1042", Html) { LogSubject = "Thank you for your order 1042" };

        // Act
        await sender.SendAsync(message, CancellationToken.None);

        // Assert
        var records = logger.Collector.GetSnapshot();
        records.Single(record => record.Level == LogLevel.Information).Message.ShouldBe(
            "Email 'Thank you for your order 1042' sent to a***@example.com, cc [], bcc [], reply-to (sender)"
        );
        records.ShouldAllBe(record => !record.Message.Contains("Ann") && !record.Message.Contains("ann.lee"));
    }

    [TestMethod]
    [DataRow("customer@shop.test", "c***@shop.test")]
    [DataRow("a@b.co", "a***@b.co")]
    [DataRow("first.last+tag@mail.example.com", "f***@mail.example.com")]
    [DataRow("not-an-address", "***")]
    [DataRow("@shop.test", "***")]
    [DataRow("", "***")]
    public void Mask_ShouldKeepOnlyTheFirstLetterAndTheDomain(string address, string expected)
    {
        // Arrange
        var input = address;

        // Act
        var masked = LogEmailSender.Mask(input);

        // Assert
        masked.ShouldBe(expected);
    }
}
