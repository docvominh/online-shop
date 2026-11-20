namespace Identity.Api.Email;

// Local development without Azure Communication Services: the email, with its link, goes to the console.
public sealed class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendAsync(string to, string subject, string html, CancellationToken cancellationToken)
    {
        logger.LogWarning("Email not sent (no ConnectionStrings:AzureCommunicationService). To: {To}, subject: {Subject}\n{Html}", to, subject, html);

        return Task.CompletedTask;
    }
}
