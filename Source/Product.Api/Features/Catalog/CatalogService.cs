using Markdig;

using Microsoft.EntityFrameworkCore;

using Product.Api.Domain;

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
    int Available,
    // Null when the product is not a laptop.
    LaptopSpecView? Spec = null,
    // The photo's credit and licence, rendered from Markdown; null when there is none.
    string? ImageCreditHtml = null
);

public sealed record LaptopSpecView(
    string Manufacturer,
    ProductLine ProductLine,
    string ModelName,
    DateOnly ReleaseDate,
    DateOnly? DiscontinuedDate,
    string Processor,
    string ProcessorMaker,
    CpuArchitecture Architecture,
    int CpuCores,
    decimal ClockGhz,
    decimal ScreenInches,
    int ResolutionWidth,
    int ResolutionHeight,
    decimal WeightKg,
    int RamMb,
    int StorageMb,
    StorageType StorageType,
    decimal? BatteryHours,
    IReadOnlyList<string> Colors,
    IReadOnlyList<LaptopFeatures> Features
)
{
    public static LaptopSpecView From(LaptopSpec spec) =>
        new (
            spec.Manufacturer.Name,
            spec.ProductLine,
            spec.ModelName,
            spec.ReleaseDate,
            spec.DiscontinuedDate,
            spec.Processor.Name,
            spec.Processor.Manufacturer.Name,
            spec.Processor.Architecture,
            spec.Processor.CpuCores,
            spec.Processor.ClockGhz,
            spec.ScreenInches,
            spec.ResolutionWidth,
            spec.ResolutionHeight,
            spec.WeightKg,
            spec.RamMb,
            spec.StorageMb,
            spec.StorageType,
            spec.BatteryHours,
            spec.Colors,
            spec.Features.Split()
        );
}

public interface ICatalogService
{
    // Published products: in stock first, then newest first. Search matches every word in the name or short description
    // (case-insensitive); tag is a tag name, the slug of a category page.
    public Task<List<ProductSummary>> SearchAsync(string? search, string? tag, CancellationToken cancellationToken);

    // Null when the product does not exist, or is not published and includeDrafts is false.
    public Task<ProductDetail?> GetAsync(string friendlyUrl, bool includeDrafts, CancellationToken cancellationToken);
}

public sealed class CatalogService(ProductDbContext db) : ICatalogService
{
    private const int SearchLimit = 48;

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

        // In stock first, before the limit, so out-of-stock products can't push buyable ones off the page.
        return await query
            .OrderByDescending(p => db.Stocks.Any(s => s.ProductId == p.Id && s.Available > 0))
            .ThenByDescending(p => p.PublishedOn)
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
            .Include(p => p.Spec!.Manufacturer)
            .Include(p => p.Spec!.Processor.Manufacturer)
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
            available,
            product.Spec is null ? null : LaptopSpecView.From(product.Spec),
            product.ImageCredit is null ? null : Markdown.ToHtml(product.ImageCredit)
        );
    }
}
