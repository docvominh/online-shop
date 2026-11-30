using System.ComponentModel.DataAnnotations;

using Microsoft.EntityFrameworkCore;

using Product.Api.Domain;

namespace Product.Api.Features.Catalog;

public enum LaptopSort
{
    Newest,
    Oldest,
    PriceAsc,
    PriceDesc,
    Lightest,
    LargestScreen,
    MostRam
}

// The laptop finder's filters, from the query string, e.g.
// /api/products/laptops?makers=Dell&chipMakers=Qualcomm or ?lines=MacBookAir&chipMakers=Apple&yearFrom=2020&weightMax=1.3&features=TouchId&sort=Lightest
// Every filter given must match; within a list (lines, chipMakers, architectures) any value matches.
public sealed record LaptopQuery(
    string? Search = null,
    // The laptop's maker (Apple, Dell); ChipMakers is its processor's (Intel, AMD, Qualcomm...).
    string[]? Makers = null,
    ProductLine[]? Lines = null,
    string[]? ChipMakers = null,
    CpuArchitecture[]? Architectures = null,
    int? YearFrom = null,
    int? YearTo = null,
    decimal? ScreenMin = null,
    decimal? ScreenMax = null,
    decimal? WeightMax = null,
    int? RamMinGb = null,
    int? StorageMinGb = null,
    StorageType? StorageType = null,
    // All of them.
    LaptopFeatures[]? Features = null,
    string? Color = null,
    decimal? PriceMin = null,
    decimal? PriceMax = null,
    bool InStock = false,
    LaptopSort Sort = LaptopSort.Newest,
    [Range(1, 10_000)] int Page = 1,
    [Range(1, LaptopCatalogService.MaxPageSize)] int PageSize = 24
);

// A card in the laptop finder: the store's ProductSummary plus the headline specs.
public sealed record LaptopSummary(
    Guid Id,
    string FriendlyUrl,
    string Name,
    string ProductImage,
    string? ShortDescription,
    decimal Price,
    decimal? PriceDiscounted,
    int Available,
    string Maker,
    ProductLine ProductLine,
    int Year,
    string Processor,
    string ProcessorMaker,
    decimal ScreenInches,
    decimal WeightKg,
    int RamMb,
    int StorageMb
);

public sealed record FacetCount(string Value, int Count);

public sealed record ValueRange(decimal Min, decimal Max);

// Each list counts the laptops each value would give with every *other* filter applied, so choosing a product line
// still shows how many the other lines have. The ranges are over the current results; null when there are none.
public sealed record LaptopFacets(
    IReadOnlyList<FacetCount> Makers,
    IReadOnlyList<FacetCount> Lines,
    IReadOnlyList<FacetCount> ChipMakers,
    IReadOnlyList<FacetCount> Architectures,
    IReadOnlyList<FacetCount> Years,
    IReadOnlyList<FacetCount> Colors,
    ValueRange? Price,
    ValueRange? WeightKg,
    ValueRange? ScreenInches
);

public sealed record LaptopPage(IReadOnlyList<LaptopSummary> Items, int Total, int Page, int PageSize, LaptopFacets Facets);

public interface ILaptopCatalogService
{
    // Published laptops matching the query, one page of them, with facet counts.
    public Task<LaptopPage> SearchAsync(LaptopQuery query, CancellationToken cancellationToken);
}

public sealed class LaptopCatalogService(ProductDbContext db) : ILaptopCatalogService
{
    public const int MaxPageSize = 48;

    // The filter a facet leaves out when counting its own values.
    private enum Facet
    {
        None,
        Maker,
        Line,
        ChipMaker,
        Architecture,
        Year,
        Color
    }

    public async Task<LaptopPage> SearchAsync(LaptopQuery query, CancellationToken cancellationToken)
    {
        var dbQuery = BuildQuery(query, Facet.None);
        var total = await dbQuery.CountAsync(cancellationToken);
        var items = await Sort(dbQuery, query.Sort)
            .Skip((query.Page - 1) * query.PageSize)
            .Take(query.PageSize)
            .Select(p => new LaptopSummary(
                    p.Id,
                    p.FriendlyUrl,
                    p.Name,
                    p.ProductImage,
                    p.ShortDescription,
                    p.Price,
                    p.PriceDiscounted,
                    db.Stocks.Where(s => s.ProductId == p.Id).Select(s => s.Available).FirstOrDefault(),
                    p.Spec!.Manufacturer.Name,
                    p.Spec.ProductLine,
                    p.Spec.ReleaseDate.Year,
                    p.Spec.Processor.Name,
                    p.Spec.Processor.Manufacturer.Name,
                    p.Spec.ScreenInches,
                    p.Spec.WeightKg,
                    p.Spec.RamMb,
                    p.Spec.StorageMb
                )
            )
            .ToListAsync(cancellationToken);

        // One aggregate row over the results; none when nothing matches.
        var ranges = await dbQuery
            .GroupBy(_ => 1)
            .Select(g => new
                {
                    PriceMin = g.Min(p => p.PriceDiscounted ?? p.Price),
                    PriceMax = g.Max(p => p.PriceDiscounted ?? p.Price),
                    WeightMin = g.Min(p => p.Spec!.WeightKg),
                    WeightMax = g.Max(p => p.Spec!.WeightKg),
                    ScreenMin = g.Min(p => p.Spec!.ScreenInches),
                    ScreenMax = g.Max(p => p.Spec!.ScreenInches)
                }
            )
            .FirstOrDefaultAsync(cancellationToken);

        var facets = new LaptopFacets(
            await CountAsync(BuildQuery(query, Facet.Maker).Select(p => p.Spec!.Manufacturer.Name), cancellationToken),
            await CountAsync(BuildQuery(query, Facet.Line).Select(p => p.Spec!.ProductLine), cancellationToken),
            await CountAsync(BuildQuery(query, Facet.ChipMaker).Select(p => p.Spec!.Processor.Manufacturer.Name), cancellationToken),
            await CountAsync(BuildQuery(query, Facet.Architecture).Select(p => p.Spec!.Processor.Architecture), cancellationToken),
            await CountAsync(BuildQuery(query, Facet.Year).Select(p => p.Spec!.ReleaseDate.Year), cancellationToken),
            await CountAsync(BuildQuery(query, Facet.Color).SelectMany(p => p.Spec!.Colors), cancellationToken),
            ranges is null ? null : new ValueRange(ranges.PriceMin, ranges.PriceMax),
            ranges is null ? null : new ValueRange(ranges.WeightMin, ranges.WeightMax),
            ranges is null ? null : new ValueRange(ranges.ScreenMin, ranges.ScreenMax)
        );

        return new LaptopPage(items, total, query.Page, query.PageSize, facets);
    }

    // GROUP BY value, ordered by value (enums are stored as text, so alphabetically).
    private static async Task<IReadOnlyList<FacetCount>> CountAsync<T>(IQueryable<T> values, CancellationToken cancellationToken)
    {
        var counts = await values
            .GroupBy(v => v)
            .Select(g => new { g.Key, Count = g.Count() })
            .OrderBy(g => g.Key)
            .ToListAsync(cancellationToken);

        return counts.Select(c => new FacetCount(c.Key!.ToString()!, c.Count)).ToList();
    }

    private IQueryable<Domain.Product> BuildQuery(LaptopQuery q, Facet except)
    {
        var query = db.Products.AsNoTracking().Where(p => p.Published && p.Spec != null);

        foreach (var word in (q.Search ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            // PostgreSQL compares case-sensitively, so both sides are lower-cased.
            var lower = word.ToLowerInvariant();
            query = query.Where(p => p.Name.ToLower().Contains(lower)
                                     || p.Spec!.ModelName.ToLower().Contains(lower)
                                     || p.Spec.Processor.Name.ToLower().Contains(lower));
        }

        if (except != Facet.Maker && q.Makers is { Length: > 0 } laptopMakers)
        {
            query = query.Where(p => laptopMakers.Contains(p.Spec!.Manufacturer.Name));
        }

        if (except != Facet.Line && q.Lines is { Length: > 0 } lines)
        {
            query = query.Where(p => lines.Contains(p.Spec!.ProductLine));
        }

        if (except != Facet.ChipMaker && q.ChipMakers is { Length: > 0 } makers)
        {
            query = query.Where(p => makers.Contains(p.Spec!.Processor.Manufacturer.Name));
        }

        if (except != Facet.Architecture && q.Architectures is { Length: > 0 } architectures)
        {
            query = query.Where(p => architectures.Contains(p.Spec!.Processor.Architecture));
        }

        if (except != Facet.Year && q.YearFrom is { } from)
        {
            query = query.Where(p => p.Spec!.ReleaseDate.Year >= from);
        }

        if (except != Facet.Year && q.YearTo is { } to)
        {
            query = query.Where(p => p.Spec!.ReleaseDate.Year <= to);
        }

        if (except != Facet.Color && !string.IsNullOrWhiteSpace(q.Color))
        {
            var color = q.Color.Trim();
            query = query.Where(p => p.Spec!.Colors.Contains(color));
        }

        if (q.ScreenMin is { } screenMin)
        {
            query = query.Where(p => p.Spec!.ScreenInches >= screenMin);
        }

        if (q.ScreenMax is { } screenMax)
        {
            query = query.Where(p => p.Spec!.ScreenInches <= screenMax);
        }

        if (q.WeightMax is { } weightMax)
        {
            query = query.Where(p => p.Spec!.WeightKg <= weightMax);
        }

        if (q.RamMinGb is { } ramGb)
        {
            var ramMb = ramGb * 1024;
            query = query.Where(p => p.Spec!.RamMb >= ramMb);
        }

        if (q.StorageMinGb is { } storageGb)
        {
            var storageMb = storageGb * 1024;
            query = query.Where(p => p.Spec!.StorageMb >= storageMb);
        }

        if (q.StorageType is { } storageType)
        {
            query = query.Where(p => p.Spec!.StorageType == storageType);
        }

        if (q.Features is { Length: > 0 } wanted)
        {
            var features = wanted.Combine();
            query = query.Where(p => (p.Spec!.Features & features) == features);
        }

        if (q.PriceMin is { } priceMin)
        {
            query = query.Where(p => (p.PriceDiscounted ?? p.Price) >= priceMin);
        }

        if (q.PriceMax is { } priceMax)
        {
            query = query.Where(p => (p.PriceDiscounted ?? p.Price) <= priceMax);
        }

        if (q.InStock)
        {
            query = query.Where(p => db.Stocks.Any(s => s.ProductId == p.Id && s.Available > 0));
        }

        return query;
    }

    // Id last, so pages never overlap when the sort key ties.
    private static IQueryable<Domain.Product> Sort(IQueryable<Domain.Product> query, LaptopSort sort) =>
        (sort switch
        {
            LaptopSort.Oldest => query.OrderBy(p => p.Spec!.ReleaseDate),
            LaptopSort.PriceAsc => query.OrderBy(p => p.PriceDiscounted ?? p.Price),
            LaptopSort.PriceDesc => query.OrderByDescending(p => p.PriceDiscounted ?? p.Price),
            LaptopSort.Lightest => query.OrderBy(p => p.Spec!.WeightKg),
            LaptopSort.LargestScreen => query.OrderByDescending(p => p.Spec!.ScreenInches),
            LaptopSort.MostRam => query.OrderByDescending(p => p.Spec!.RamMb),
            _ => query.OrderByDescending(p => p.Spec!.ReleaseDate)
        }).ThenBy(p => p.Id);
}
