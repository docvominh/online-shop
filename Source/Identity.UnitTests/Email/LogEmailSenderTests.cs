using Identity.Api.Email;

using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

using Shouldly;

namespace Identity.UnitTests.Email;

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
        await sender.SendAsync("jo@shop.test", "Reset Password", Html, CancellationToken.None);

        // Assert
        var information = logger.Collector.GetSnapshot().Single(record => record.Level == LogLevel.Information);
        information.Message.ShouldBe("Email 'Reset Password' sent to jo@shop.test");
    }

    [TestMethod]
    public async Task SendAsync_ShouldLogTheLink_OnlyAtDebug()
    {
        // Arrange
        FakeLogger<LogEmailSender> logger = new ();
        LogEmailSender sender = new (logger);

        // Act
        await sender.SendAsync("jo@shop.test", "Reset Password", Html, CancellationToken.None);

        // Assert
        var records = logger.Collector.GetSnapshot();
        records.Where(record => record.Level > LogLevel.Debug).ShouldAllBe(record => !record.Message.Contains("reset-password?code="));
        records.ShouldContain(record => record.Level == LogLevel.Debug && record.Message.Contains("reset-password?code=abc"));
    }
}
