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
    public async Task SendAsync_ShouldLogThatTheEmailWasSent()
    {
        // Arrange
        FakeLogger<LogEmailSender> logger = new ();
        LogEmailSender sender = new (logger);

        // Act
        await sender.SendAsync(new EmailMessage("jo@shop.test", "Reset Password", Html), CancellationToken.None);

        // Assert
        var information = logger.Collector.GetSnapshot().Single(record => record.Level == LogLevel.Information);
        information.Message.ShouldBe("Email 'Reset Password' sent to jo@shop.test, cc [], bcc [], reply-to (sender)");
    }

    [TestMethod]
    public async Task SendAsync_ShouldLogCopiesAndReplyTo()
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
            "Email 'Order 1042' sent to jo@shop.test, cc [owner@shop.test, sales@shop.test], bcc [archive@shop.test], reply-to owner@shop.test"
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
}
