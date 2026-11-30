using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Shared.Web;

namespace Product.Api.Features.Manage;

// Admin pages of the store. The Admin role comes from the access token (`roles` claim).
[ApiController]
[Route("api/manager/products")]
[Produces("application/json")]
[Authorize(Roles = Roles.Admin)]
public class ManagerProductController(IProductAdminService productService) : ControllerBase
{
    [HttpGet]
    public async Task<List<ManagedProduct>> GetAll(CancellationToken cancellationToken) =>
        (await productService.GetAllAsync(cancellationToken)).Select(ManagedProduct.From).ToList();

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ProductForm>> Get(Guid id, CancellationToken cancellationToken) =>
        await productService.GetAsync(id, cancellationToken) is { } product ? ProductForm.From(product) : NotFound();

    [HttpPost]
    [ProducesResponseType<ProductForm>(StatusCodes.Status201Created)]
    public async Task<IActionResult> Create(SaveProductRequest request, CancellationToken cancellationToken)
    {
        var product = await productService.CreateAsync(request, Actor, cancellationToken);

        return CreatedAtAction(nameof(Get), new { id = product.Id }, ProductForm.From(product));
    }

    [HttpPut("{id:guid}")]
    public async Task<ActionResult<ProductForm>> Update(Guid id, SaveProductRequest request, CancellationToken cancellationToken) =>
        await productService.UpdateAsync(id, request, Actor, cancellationToken) is { } product ? ProductForm.From(product) : NotFound();

    // Recorded as CreatedBy / ModifiedBy / PublishedBy.
    private string Actor => User.Identity?.Name ?? throw new InvalidOperationException("The access token has no name claim.");
}

// Choices for a laptop's specification on the product form.
[ApiController]
[Route("api/manager")]
[Produces("application/json")]
[Authorize(Roles = Roles.Admin)]
public class ManagerLaptopLookupController(IProductAdminService productService) : ControllerBase
{
    [HttpGet("manufacturers")]
    public Task<List<ManufacturerOption>> Manufacturers(CancellationToken cancellationToken) =>
        productService.GetManufacturersAsync(cancellationToken);

    [HttpGet("processors")]
    public Task<List<ProcessorOption>> Processors(CancellationToken cancellationToken) =>
        productService.GetProcessorsAsync(cancellationToken);
}

[ApiController]
[Route("api/manager/tags")]
[Produces("application/json")]
[Authorize(Roles = Roles.Admin)]
public class ManagerTagController(ITagAdminService tagService) : ControllerBase
{
    [HttpGet]
    public async Task<List<ManagedTag>> GetAll(CancellationToken cancellationToken) =>
        (await tagService.GetAllAsync(cancellationToken)).Select(ManagedTag.From).ToList();

    [HttpPost]
    public async Task<ManagedTag> Create(SaveTagRequest request, CancellationToken cancellationToken) =>
        ManagedTag.From(await tagService.CreateAsync(request, cancellationToken));

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(Guid id, SaveTagRequest request, CancellationToken cancellationToken) =>
        await tagService.UpdateAsync(id, request, cancellationToken) is null ? NotFound() : NoContent();
}
