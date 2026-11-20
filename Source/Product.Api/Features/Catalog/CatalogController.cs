using Microsoft.AspNetCore.Mvc;

namespace Product.Api.Features.Catalog;

// The public store: open to guests.
[ApiController]
[Route("api/products")]
[Produces("application/json")]
public class CatalogController(ICatalogService catalogService) : ControllerBase
{
    // Header search and category pages: /api/products?search=fuse box, /api/products?tag=fuse-box
    [HttpGet]
    public Task<List<ProductSummary>> Search([FromQuery] string? search, [FromQuery] string? tag, CancellationToken cancellationToken) =>
        catalogService.SearchAsync(search, tag, cancellationToken);

    [HttpGet("{url}")]
    public async Task<ActionResult<ProductDetail>> Get(string url, CancellationToken cancellationToken) =>
        await catalogService.GetAsync(url, cancellationToken) is { } product ? product : NotFound();
}
