using System.ComponentModel.DataAnnotations;

using Inventory.Api.Domain;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

using Shared.Web;

namespace Inventory.Api.Features.Stock;

public sealed record StockResponse(Guid ProductId, int OnHand, int Reserved, int Available)
{
    public static StockResponse From(StockItem item) => new (item.ProductId, item.OnHand, item.Reserved, item.Available);
}

public sealed record SetStockRequest([Range(0, int.MaxValue)] int OnHand);

// The Admin app's inventory page.
[ApiController]
[Route("api/manager/stock")]
[Produces("application/json")]
[Authorize(Roles = Roles.Admin)]
public class StockController(IStockService stockService) : ControllerBase
{
    public const string ChangedWhileEditing = "Stock changed while you were editing. Reload and try again.";

    // Only products with a stock record; a product without one can't be ordered.
    [HttpGet]
    public async Task<List<StockResponse>> GetAll(CancellationToken cancellationToken) =>
        (await stockService.GetAllAsync(cancellationToken)).Select(StockResponse.From).ToList();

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
        catch (DbUpdateConcurrencyException)
        {
            // An order reserved or settled this product's stock between loading and saving (StockItem.Version).
            return Problem(ChangedWhileEditing, statusCode: StatusCodes.Status409Conflict);
        }
    }
}
