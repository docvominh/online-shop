using Microsoft.Extensions.Logging;

namespace Shared.Web.Email;

// This is an example project: no email is ever sent, it is only logged. Logs may leave the machine (Loki), so the
// Information line holds no personal data: addresses are masked (a***@shop.test) and the subject is the message's
// LogSubject when it has one. The full body, with its links (confirm email, reset password, order page), is only
// logged at Debug level.
public sealed class LogEmailSender(ILogger<LogEmailSender> logger) : IEmailSender
{
    public Task SendAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var subject = message.LogSubject ?? message.Subject;

        logger.LogInformation(
            "Email '{Subject}' sent to {To}, cc [{Cc}], bcc [{Bcc}], reply-to {ReplyTo}",
            subject,
            Mask(message.To),
            string.Join(", ", message.Cc.Select(Mask)),
            string.Join(", ", message.Bcc.Select(Mask)),
            message.ReplyTo is null ? "(sender)" : Mask(message.ReplyTo)
        );
        logger.LogDebug("Email '{Subject}' body: {Html}", subject, message.Html);

        return Task.CompletedTask;
    }

    // Enough to tell addresses apart, not to know whose they are: customer@shop.test → c***@shop.test.
    public static string Mask(string address)
    {
        var at = address.LastIndexOf('@');

        return at <= 0 ? "***" : $"{address[0]}***{address[at..]}";
    }
}
