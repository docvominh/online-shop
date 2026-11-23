namespace Product.Api.Domain;

// An image or document uploaded for a product, stored in Blob storage. ProductId is null while the product is still
// being created; saving it links its uploads.
public class ProductFile
{
    private ProductFile() { } // For EF Core.

    public ProductFile(Guid id, Guid? productId, string name, string blobName, string url, string contentType, long size, DateTimeOffset createdOn)
    {
        Id = id;
        ProductId = productId;
        Name = name;
        BlobName = blobName;
        Url = url;
        ContentType = contentType;
        Size = size;
        CreatedOn = createdOn;
    }

    public Guid Id { get; private init; }

    public Guid? ProductId { get; private set; }

    // As uploaded, e.g. fuse-box.png.
    public string Name { get; private init; } = null!;

    // Unique within the container, e.g. 3f2c…/fuse-box.png.
    public string BlobName { get; private init; } = null!;

    // Where browsers load it from (Storage:PublicUrl).
    public string Url { get; private init; } = null!;

    public string ContentType { get; private init; } = null!;

    public long Size { get; private init; }

    public DateTimeOffset CreatedOn { get; private init; }

    public void LinkTo(Guid productId) => ProductId ??= productId;
}
