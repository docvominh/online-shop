namespace Shared.Web.Email;

public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

// Cc and Bcc copy the shop, e.g. on order emails; ReplyTo is where the customer's reply goes when it isn't the sender.
public sealed record EmailMessage(string To, string Subject, string Html)
{
    public IReadOnlyList<string> Cc { get; init; } = [];

    public IReadOnlyList<string> Bcc { get; init; } = [];

    public string? ReplyTo { get; init; }
}
