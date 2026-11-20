using Microsoft.AspNetCore.Mvc;

namespace Payment.Api.Features.Payments;

// Stripe calls this when a Checkout session is paid, expires or its delayed payment fails; see README.md for the Stripe side.
[ApiController]
[Route("api/stripe/webhook")]
public class StripeWebhookController(IPaymentService paymentService) : ControllerBase
{
    // The raw body is read as is: the signature is computed over the exact bytes Stripe sent.
    [HttpPost]
    public async Task<IActionResult> Receive(CancellationToken cancellationToken)
    {
        using StreamReader reader = new (Request.Body);
        var json = await reader.ReadToEndAsync(cancellationToken);

        return await paymentService.HandleWebhookAsync(json, Request.Headers["Stripe-Signature"], cancellationToken)
            ? Ok()
            : BadRequest();
    }
}
