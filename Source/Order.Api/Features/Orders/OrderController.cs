using Microsoft.AspNetCore.Mvc;

using Shared.Observability;

namespace Order.Api.Features.Orders;

[ApiController]
[Route("api/orders")]
[Produces("application/json")]
[CorrelationScope]
public class OrderController(IOrderService orderService) : ControllerBase
{
    // Prices the cart for the cart page; nothing is saved.
    [HttpPost("quote")]
    public Task<CartQuote> Quote(QuoteRequest request, CancellationToken cancellationToken) =>
        orderService.QuoteAsync(request.Items, cancellationToken);

    // Accepted, not Created: the order is saved, but stock and payment are settled afterwards by the saga.
    [HttpPost]
    [ProducesResponseType<CheckoutResponse>(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> Checkout(CheckoutRequest request, CancellationToken cancellationToken)
    {
        try
        {
            var orderId = await orderService.CheckoutAsync(request, cancellationToken);

            return AcceptedAtAction(nameof(Get), new { orderId }, new CheckoutResponse(orderId));
        }
        catch (Exception e) when (e is UnavailableProductsException or OutOfStockException)
        {
            ModelState.AddModelError(nameof(request.Items), e.Message);

            return ValidationProblem();
        }
    }

    // Accepted: the Stripe Checkout page's URL appears on the order (GET) a moment later. 409 when the order isn't
    // awaiting payment.
    [HttpPost("{orderId:guid}/pay-by-card")]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    public async Task<IActionResult> PayByCard(Guid orderId, CancellationToken cancellationToken) =>
        await orderService.PayByCardAsync(orderId, cancellationToken) switch
        {
            PayByCardResult.Requested => Accepted(),
            PayByCardResult.NotFound => NotFound(),
            _ => Problem("This order isn't waiting for payment.", statusCode: StatusCodes.Status409Conflict)
        };

    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<OrderResponse>> Get(Guid orderId, CancellationToken cancellationToken) =>
        await orderService.GetAsync(orderId, cancellationToken) is { } order ? order : NotFound();
}
