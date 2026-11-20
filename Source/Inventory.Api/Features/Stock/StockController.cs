using System.ComponentModel.DataAnnotations;

using Inventory.Api.Domain;

using Microsoft.AspNetCore.Mvc;

namespace Inventory.Api.Features.Stock;

public sealed record StockResponse(Guid ProductId, int OnHand, int Reserved, int Available)
{
    public static StockResponse From(StockItem item) => new (item.ProductId, item.OnHand, item.Reserved, item.Available);
}

public sealed record SetStockRequest([Range(0, int.MaxValue)] int OnHand);

// TODO: restrict to managers once authentication (Entra External ID) is added; it is open for now.
[ApiController]
[Route("api/stock")]
[Produces("application/json")]
public class StockController(IStockService stockService) : ControllerBase
{
    [HttpGet("{productId:guid}")]
    public async Task<ActionResult<StockResponse>> Get(Guid productId, CancellationToken cancellationToken) =>
        await stockService.GetAsync(productId, cancellationToken) is { } item ? StockResponse.From(item) : NotFound();

    // Sets the counted units on hand; creates the product's stock record the first time.
    [HttpPut("{productId:guid}")]
    public async Task<ActionResult<StockResponse>> Set(Guid productId, SetStockRequest request, CancellationToken cancellationToken)
    {
        try
        {
            return StockResponse.From(await stockService.SetOnHandAsync(productId, request.OnHand, cancellationToken));
        }
        catch (InvalidOperationException e)
        {
            ModelState.AddModelError(nameof(request.OnHand), e.Message);

            return ValidationProblem();
        }
    }
}
