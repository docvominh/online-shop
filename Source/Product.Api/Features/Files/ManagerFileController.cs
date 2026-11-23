using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using Shared.Web;

namespace Product.Api.Features.Files;

// Images and documents of products, for the Admin app's attachment panel.
[ApiController]
[Route("api/manager/files")]
[Produces("application/json")]
[Authorize(Roles = Roles.Admin)]
public class ManagerFileController(IFileService fileService) : ControllerBase
{
    public const int MaxUploadBytes = 20 * 1024 * 1024;

    [HttpGet]
    public Task<List<ManagedFile>> GetByProduct([FromQuery] Guid productId, CancellationToken cancellationToken) =>
        fileService.GetByProductAsync(productId, cancellationToken);

    // productId is left out while the product is being created; saving it links the uploads (SaveProductRequest.FileIds).
    // Form files are streamed from the request body straight to Blob storage.
    [HttpPost]
    [RequestSizeLimit(MaxUploadBytes)]
    [RequestFormLimits(MultipartBodyLengthLimit = MaxUploadBytes)]
    public Task<List<ManagedFile>> Upload([FromForm] Guid? productId, [FromForm] List<IFormFile> files, CancellationToken cancellationToken) =>
        fileService.UploadAsync(
            productId,
            files.Select(file => new UploadFile(file.FileName, file.ContentType, file.Length, file.OpenReadStream())).ToList(),
            cancellationToken
        );

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken) =>
        await fileService.DeleteAsync(id, cancellationToken) ? NoContent() : NotFound();
}
