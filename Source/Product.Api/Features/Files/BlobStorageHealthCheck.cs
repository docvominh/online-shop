using Azure.Storage.Blobs;

using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Product.Api.Features.Files;

// /health/ready: Healthy while Blob storage answers. The product container may not exist yet (the first upload creates
// it), so only reaching the account matters.
public sealed class BlobStorageHealthCheck(BlobServiceClient blobs) : IHealthCheck
{
    public const string Name = "blob-storage";

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await blobs.GetBlobContainerClient(BlobFileStorage.Container).ExistsAsync(cancellationToken);

            return HealthCheckResult.Healthy();
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy(exception: e);
        }
    }
}
