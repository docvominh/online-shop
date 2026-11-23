using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace Product.Api.Features.Files;

// Where uploaded files' bytes live. Blob storage (azurite locally); faked in tests.
public interface IFileStorage
{
    public Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken);

    public Task DeleteAsync(string blobName, CancellationToken cancellationToken);
}

// Container "product", readable by anyone so the Store can show the images; only the API writes.
public sealed class BlobFileStorage(BlobServiceClient blobs) : IFileStorage
{
    public const string Container = "product";

    public async Task UploadAsync(string blobName, Stream content, string contentType, CancellationToken cancellationToken)
    {
        var container = blobs.GetBlobContainerClient(Container);
        await container.CreateIfNotExistsAsync(PublicAccessType.Blob, cancellationToken: cancellationToken);
        await container.GetBlobClient(blobName)
            .UploadAsync(content, new BlobUploadOptions { HttpHeaders = new BlobHttpHeaders { ContentType = contentType } }, cancellationToken);
    }

    public Task DeleteAsync(string blobName, CancellationToken cancellationToken) =>
        blobs.GetBlobContainerClient(Container).DeleteBlobIfExistsAsync(blobName, cancellationToken: cancellationToken);
}
