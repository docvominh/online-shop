using Microsoft.AspNetCore.Mvc;

using Shared.Web;

namespace Product.Api.Features.Catalog;

// The public store: open to guests.
[ApiController]
[Route("api/products")]
[Produces("application/json")]
public class CatalogController(ICatalogService catalogService, ILaptopCatalogService laptopCatalogService) : ControllerBase
{
    // Header search and category pages: /api/products?search=fuse box, /api/products?tag=fuse-box
    [HttpGet]
    public Task<List<ProductSummary>> Search([FromQuery] string? search, [FromQuery] string? tag, CancellationToken cancellationToken) =>
        catalogService.SearchAsync(search, tag, cancellationToken);

    // The laptop finder: filters, sorting, paging and facet counts (see LaptopQuery).
    [HttpGet("laptops")]
    public Task<LaptopPage> Laptops([FromQuery] LaptopQuery query, CancellationToken cancellationToken) =>
        laptopCatalogService.SearchAsync(query, cancellationToken);

    // A signed-in Admin also gets unpublished products, so the Admin app can preview a draft on its real page.
    [HttpGet("{url}")]
    public async Task<ActionResult<ProductDetail>> Get(string url, CancellationToken cancellationToken) =>
        await catalogService.GetAsync(url, User.IsInRole(Roles.Admin), cancellationToken) is { } product ? product : NotFound();
}
