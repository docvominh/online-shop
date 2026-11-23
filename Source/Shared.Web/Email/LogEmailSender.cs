using Microsoft.Extensions.Logging;

namespace Shared.Web.Email;

// This is an example project: no email is ever sent, it is only logged. The body, with its links (confirm email, reset
// password, order page), is logged at Debug level.
public sealed class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        logger.LogInformation(
            "Email '{Subject}' sent to {To}, cc [{Cc}], bcc [{Bcc}], reply-to {ReplyTo}",
            message.Subject,
            message.To,
            string.Join(", ", message.Cc),
            string.Join(", ", message.Bcc),
            message.ReplyTo ?? "(sender)"
        );
        logger.LogDebug("Email '{Subject}' body: {Html}", message.Subject, message.Html);

        return Task.CompletedTask;
    }
}
