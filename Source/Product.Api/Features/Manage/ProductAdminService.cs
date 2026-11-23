using MassTransit;

using Microsoft.EntityFrameworkCore;

using Product.Api.Features.Files;

using Shared.Contracts;

namespace Product.Api.Features.Manage;

public interface IProductAdminService
{
    public Task<List<Domain.Product>> GetAllAsync(CancellationToken cancellationToken);

    public Task<Domain.Product?> GetAsync(Guid id, CancellationToken cancellationToken);

    // Both throw ValidationException for an unknown tag, a FriendlyUrl already in use, or a discount above the price.
    // Every save tells Order what checkout needs to know about the product (ProductUpdated).
    public Task<Domain.Product> CreateAsync(SaveProductRequest request, string actor, CancellationToken cancellationToken);

    // Null when there is no such product.
    public Task<Domain.Product?> UpdateAsync(Guid id, SaveProductRequest request, string actor, CancellationToken cancellationToken);
}

public sealed class ProductAdminService(ProductDbContext db, IPublishEndpoint publishEndpoint, TimeProvider timeProvider, IFileService files)
    : IProductAdminService
{
    public Task<List<Domain.Product>> GetAllAsync(CancellationToken cancellationToken) =>
        db.Products.AsNoTracking().OrderByDescending(p => p.CreatedOn).ToListAsync(cancellationToken);

    public Task<Domain.Product?> GetAsync(Guid id, CancellationToken cancellationToken) =>
        db.Products.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public async Task<Domain.Product> CreateAsync(SaveProductRequest request, string actor, CancellationToken cancellationToken)
    {
        var tags = await ValidateAsync(null, request, cancellationToken);
        var product = new Domain.Product(Guid.NewGuid(), request.ToDetails(), tags, actor, timeProvider.GetUtcNow());

        db.Products.Add(product);
        await files.LinkAsync(product.Id, request.FileIds ?? [], cancellationToken);
        await SaveAsync(product, cancellationToken);

        return product;
    }

    public async Task<Domain.Product?> UpdateAsync(Guid id, SaveProductRequest request, string actor, CancellationToken cancellationToken)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null)
        {
            return null;
        }

        var tags = await ValidateAsync(id, request, cancellationToken);
        product.Update(request.ToDetails(), tags, actor, timeProvider.GetUtcNow());
        await SaveAsync(product, cancellationToken);

        return product;
    }

    private async Task<List<Domain.Tag>> ValidateAsync(Guid? productId, SaveProductRequest request, CancellationToken cancellationToken)
    {
        if (request.PriceDiscounted > request.Price)
        {
            throw new ValidationException(nameof(request.PriceDiscounted), "The discounted price can't be higher than the price.");
        }

        var url = request.FriendlyUrl.Trim().ToLowerInvariant();

        if (await db.Products.AnyAsync(p => p.FriendlyUrl == url && p.Id != productId, cancellationToken))
        {
            throw new ValidationException(nameof(request.FriendlyUrl), $"Another product already uses the URL '{url}'.");
        }

        var tagIds = request.SelectedTagIds.Distinct().ToList();
        var tags = await db.Tags.Where(t => tagIds.Contains(t.Id)).ToListAsync(cancellationToken);

        return tags.Count == tagIds.Count
            ? tags
            : throw new ValidationException(nameof(request.SelectedTagIds), "Some selected tags no longer exist.");
    }

    // The event goes to the outbox and is saved in the same transaction as the product.
    private async Task SaveAsync(Domain.Product product, CancellationToken cancellationToken)
    {
        await publishEndpoint.Publish(
            new ProductUpdated(
                product.Id,
                product.Name,
                product.UnitPrice,
                product.FriendlyUrl,
                product.ProductImage,
                product.ProductSize == Domain.ProductSize.Large,
                product.Published
            ),
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
    }
}
