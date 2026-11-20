namespace Identity.Api.Email;

// This is an example project: no email is ever sent, it is only logged. The body, with its link (confirm email, reset
// password), is logged at Debug level.
public sealed class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string html, CancellationToken cancellationToken)
    {
        logger.LogInformation("Email '{Subject}' sent to {To}", subject, to);
        logger.LogDebug("Email '{Subject}' body: {Html}", subject, html);

        return Task.CompletedTask;
    }
}
