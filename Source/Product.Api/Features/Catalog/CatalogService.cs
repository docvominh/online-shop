using Markdig;

using Microsoft.EntityFrameworkCore;

namespace Product.Api.Features.Catalog;

// Public view of a product: partner pricing is deliberately left out. Available is the units a customer can buy now
// (Inventory's count, copied from StockChanged); 0 for a product without stock.
public sealed record ProductSummary(
    Guid Id,
    string FriendlyUrl,
    string Name,
    string ProductImage,
    string? ShortDescription,
    decimal Price,
    decimal? PriceDiscounted,
    int Available
);

// Public product page: description rendered from Markdown. Draft is true only in an admin's preview of an unpublished
// product.
public sealed record ProductDetail(
    Guid Id,
    string FriendlyUrl,
    string Name,
    string ProductImage,
    string? ShortDescription,
    string DescriptionHtml,
    decimal Price,
    decimal? PriceDiscounted,
    bool LargeItem,
    IReadOnlyList<string> Tags,
    bool Draft,
    int Available
);

public interface ICatalogService
{
    // Published products, newest first. Search matches every word in the name or short description (case-insensitive);
    // tag is a tag name, the slug of a category page.
    public Task<List<ProductSummary>> SearchAsync(string? search, string? tag, CancellationToken cancellationToken);

    // Null when the product does not exist, or is not published and includeDrafts is false.
    public Task<ProductDetail?> GetAsync(string friendlyUrl, bool includeDrafts, CancellationToken cancellationToken);
}

public sealed class CatalogService(ProductDbContext db) : ICatalogService
{
    public const int SearchLimit = 48;

    public async Task<List<ProductSummary>> SearchAsync(string? search, string? tag, CancellationToken cancellationToken)
    {
        var query = db.Products.AsNoTracking().Where(p => p.Published);

        foreach (var word in (search ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            // PostgreSQL compares case-sensitively, so both sides are lower-cased.
            var lower = word.ToLowerInvariant();
            query = query.Where(p => p.Name.ToLower().Contains(lower)
                                     || (p.ShortDescription != null && p.ShortDescription.ToLower().Contains(lower)));
        }

        if (!string.IsNullOrWhiteSpace(tag))
        {
            query = query.Where(p => p.Tags.Any(t => t.Name == tag));
        }

        return await query
            .OrderByDescending(p => p.PublishedOn)
            .Take(SearchLimit)
            .Select(p => new ProductSummary(
                    p.Id,
                    p.FriendlyUrl,
                    p.Name,
                    p.ProductImage,
                    p.ShortDescription,
                    p.Price,
                    p.PriceDiscounted,
                    db.Stocks.Where(s => s.ProductId == p.Id).Select(s => s.Available).FirstOrDefault()
                )
            )
            .ToListAsync(cancellationToken);
    }

    public async Task<ProductDetail?> GetAsync(string friendlyUrl, bool includeDrafts, CancellationToken cancellationToken)
    {
        var url = friendlyUrl.ToLowerInvariant();
        var product = await db.Products.AsNoTracking()
            .FirstOrDefaultAsync(p => p.FriendlyUrl == url && (p.Published || includeDrafts), cancellationToken);

        if (product is null)
        {
            return null;
        }

        var available = await db.Stocks.Where(s => s.ProductId == product.Id).Select(s => s.Available).FirstOrDefaultAsync(cancellationToken);

        return new ProductDetail(
            product.Id,
            product.FriendlyUrl,
            product.Name,
            product.ProductImage,
            product.ShortDescription,
            Markdown.ToHtml(product.Description ?? string.Empty),
            product.Price,
            product.PriceDiscounted,
            product.ProductSize == Domain.ProductSize.Large,
            product.Tags.Select(t => t.Name).Order().ToList(),
            !product.Published,
            available
        );
    }
}
