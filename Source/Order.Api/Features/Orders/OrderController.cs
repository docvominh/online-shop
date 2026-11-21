using Microsoft.AspNetCore.Mvc;

namespace Order.Api.Features.Orders;

[ApiController]
[Route("api/orders")]
[Produces("application/json")]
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
        catch (UnavailableProductsException e)
        {
            ModelState.AddModelError(nameof(request.Items), e.Message);

            return ValidationProblem();
        }
    }

    [HttpGet("{orderId:guid}")]
    public async Task<ActionResult<OrderResponse>> Get(Guid orderId, CancellationToken cancellationToken) =>
        await orderService.GetAsync(orderId, cancellationToken) is { } order ? order : NotFound();
}
