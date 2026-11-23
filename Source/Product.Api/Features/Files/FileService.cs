using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

using Product.Api.Domain;
using Product.Api.Features.Manage;

namespace Product.Api.Features.Files;

public sealed record UploadFile(string Name, string ContentType, long Size, Stream Content);

public sealed record ManagedFile(Guid Id, string Name, string Url, long Size)
{
    public static ManagedFile From(ProductFile file) => new (file.Id, file.Name, file.Url, file.Size);
}

// Storage:PublicUrl is the container's parent as browsers reach it: the storage account (or a CDN) in production,
// /devstoreaccount1 locally, where the apps' dev proxies forward it to azurite.
public sealed class StorageOptions
{
    public const string Section = "Storage";

    public string PublicUrl { get; init; } = "";
}

public interface IFileService
{
    public Task<List<ManagedFile>> GetByProductAsync(Guid productId, CancellationToken cancellationToken);

    // Throws ValidationException for a type that isn't allowed, before anything is uploaded.
    public Task<List<ManagedFile>> UploadAsync(Guid? productId, IReadOnlyList<UploadFile> files, CancellationToken cancellationToken);

    // False when there is no such file.
    public Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken);

    // Links uploads made while the product was being created. Files already linked to a product are left alone.
    // Saved by the caller.
    public Task LinkAsync(Guid productId, IReadOnlyList<Guid> fileIds, CancellationToken cancellationToken);
}

public sealed class FileService(ProductDbContext db, IFileStorage storage, IOptions<StorageOptions> options, TimeProvider time) : IFileService
{
    public const string FilesField = "files";

    // Served with the uploaded content type; SVG is left out because it can carry scripts.
    public static readonly string[] ContentTypes = ["image/jpeg", "image/png", "image/gif", "image/webp", "application/pdf"];

    public Task<List<ManagedFile>> GetByProductAsync(Guid productId, CancellationToken cancellationToken) =>
        db.ProductFiles.AsNoTracking()
            .Where(f => f.ProductId == productId)
            .OrderBy(f => f.CreatedOn)
            .Select(f => new ManagedFile(f.Id, f.Name, f.Url, f.Size))
            .ToListAsync(cancellationToken);

    public async Task<List<ManagedFile>> UploadAsync(Guid? productId, IReadOnlyList<UploadFile> files, CancellationToken cancellationToken)
    {
        if (files.Count == 0)
        {
            throw new ValidationException(FilesField, "Choose a file to upload.");
        }

        if (files.FirstOrDefault(f => !ContentTypes.Contains(f.ContentType, StringComparer.OrdinalIgnoreCase)) is { } rejected)
        {
            throw new ValidationException(FilesField, $"{rejected.Name} is not an image (JPEG, PNG, GIF, WebP) or PDF.");
        }

        List<ProductFile> uploaded = [];

        foreach (var file in files)
        {
            var name = Path.GetFileName(file.Name);
            var blobName = $"{Guid.NewGuid():N}/{SafeName(name)}";
            await storage.UploadAsync(blobName, file.Content, file.ContentType, cancellationToken);

            var entity = new ProductFile(Guid.NewGuid(), productId, name, blobName, PublicUrl(blobName), file.ContentType.ToLowerInvariant(), file.Size,
                time.GetUtcNow());
            db.ProductFiles.Add(entity);
            uploaded.Add(entity);
        }

        await db.SaveChangesAsync(cancellationToken);

        return uploaded.Select(ManagedFile.From).ToList();
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        if (await db.ProductFiles.FirstOrDefaultAsync(f => f.Id == id, cancellationToken) is not { } file)
        {
            return false;
        }

        await storage.DeleteAsync(file.BlobName, cancellationToken);
        db.ProductFiles.Remove(file);
        await db.SaveChangesAsync(cancellationToken);

        return true;
    }

    public async Task LinkAsync(Guid productId, IReadOnlyList<Guid> fileIds, CancellationToken cancellationToken)
    {
        if (fileIds.Count == 0)
        {
            return;
        }

        var files = await db.ProductFiles.Where(f => fileIds.Contains(f.Id) && f.ProductId == null).ToListAsync(cancellationToken);
        files.ForEach(f => f.LinkTo(productId));
    }

    private string PublicUrl(string blobName) => $"{options.Value.PublicUrl.TrimEnd('/')}/{BlobFileStorage.Container}/{blobName}";

    // Keeps URLs readable and safe: letters, digits, dot, dash and underscore; anything else becomes a dash.
    private static string SafeName(string name)
    {
        var safe = new string(name.Select(c => char.IsAsciiLetterOrDigit(c) || c is '.' or '-' or '_' ? c : '-').ToArray()).Trim('-', '.');

        return safe.Length == 0 ? "file" : safe[..Math.Min(safe.Length, 100)];
    }
}
