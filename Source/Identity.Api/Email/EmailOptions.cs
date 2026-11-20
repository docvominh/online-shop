using System.ComponentModel.DataAnnotations;

namespace Identity.Api.Email;

public sealed class EmailOptions
{
    public const string Section = "Email";

    // Origin of the store, for the links in emails, e.g. https://localhost:4200.
    [Required] public string ClientUrl { get; init; } = "";

    // Azure Communication Services sender, e.g. DoNotReply@<your domain>.
    public string SenderAddress { get; init; } = "";
}
