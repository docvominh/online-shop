using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Payment.UnitTests;

// Builds Checkout events and signs them the way Stripe does, so webhook tests use real signature checks.
// Ported from custom-electrical's TestUtilities.
public static class StripeWebhook
{
    public const string Secret = "whsec_test_secret";

    public static string CheckoutEvent(
        Guid orderId,
        string type = "checkout.session.completed",
        string status = "complete",
        string paymentStatus = "paid",
        string sessionId = "cs_1"
    ) =>
        JsonSerializer.Serialize(
            new
            {
                id = $"evt_{Guid.NewGuid():N}",
                @object = "event",
                api_version = "2020-08-27",
                created = DateTimeOffset.UtcNow.ToUnixTimeSeconds(),
                type,
                data = new
                {
                    @object = new
                    {
                        id = sessionId,
                        @object = "checkout.session",
                        status,
                        payment_status = paymentStatus,
                        client_reference_id = orderId.ToString(),
                        payment_intent = "pi_1"
                    }
                }
            }
        );

    // Stripe-Signature header: t=<unix time>,v1=<HMAC-SHA256 of "<t>.<payload>">.
    public static string Sign(string json, string secret = Secret)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var signature = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), Encoding.UTF8.GetBytes($"{timestamp}.{json}"));

        return $"t={timestamp},v1={Convert.ToHexStringLower(signature)}";
    }
}
