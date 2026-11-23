namespace Order.Api.Features.Emails;

// Who else gets the order emails (section OrderEmail), as custom-electrical's CarbonCopies / BlindCarbonCopies: the shop
// owner is copied, so they hear about every order. ReplyTo is where the customer's reply goes; unset, it goes to the sender.
public sealed class OrderEmailOptions
{
    public const string Section = "OrderEmail";

    public string[] Cc { get; init; } = [];

    public string[] Bcc { get; init; } = [];

    public string? ReplyTo { get; init; }
}
