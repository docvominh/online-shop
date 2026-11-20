namespace Payment.Api.Features.Payments;

public class StripeOptions
{
    public const string Section = "Stripe";

    public required string SecretKey { get; init; }

    // Signing secret (whsec_...) of the webhook endpoint, or of `stripe listen` locally; see README.md.
    public string? WebhookSecret { get; init; }

    // The Angular store; Stripe sends the customer back to its order page.
    public required string ClientUrl { get; init; }

    public string Currency { get; init; } = "aud";
}
