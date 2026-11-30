using Microsoft.EntityFrameworkCore;

using Product.Api;
using Product.Api.Domain;
using Product.Api.Features.Manage;

namespace Product.UnitTests;

internal static class TestData
{
    public static readonly DateTimeOffset Now = new (2026, 11, 20, 9, 0, 0, TimeSpan.Zero);

    public static ProductDbContext NewDb() =>
        new (new DbContextOptionsBuilder<ProductDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);

    public static ProductDetails Details(
        string name = "Fuse box 12 way",
        string url = "fuse-box-12",
        decimal price = 100m,
        decimal? discounted = null,
        bool published = true,
        string? shortDescription = null,
        string? description = null,
        LaptopSpecDetails? spec = null
    ) =>
        new (name, url, "https://img/fuse.png", shortDescription, description, ProductSize.Medium, price, discounted, 70m, published, spec);

    public static SaveProductRequest Request(
        IReadOnlyList<Guid> tagIds,
        string url = "fuse-box-12",
        decimal price = 100m,
        decimal? discounted = null,
        SaveLaptopSpecRequest? spec = null
    ) =>
        new ("Fuse box 12 way", url, "https://img/fuse.png", null, null, ProductSize.Medium, price, discounted, 70m, true, tagIds, null, spec);

    public static Manufacturer NewManufacturer(string name = "Apple") => new (Guid.NewGuid(), name, "United States");

    public static Processor NewProcessor(Manufacturer maker, string name = "Apple M3 (8-core)", CpuArchitecture architecture = CpuArchitecture.Arm64) =>
        new (Guid.NewGuid(), maker.Id, name, name, architecture, 8, 4.05m);

    public static LaptopSpecDetails Spec(
        Manufacturer maker,
        Processor processor,
        ProductLine line = ProductLine.MacBookAir,
        int year = 2024,
        decimal screen = 13.6m,
        decimal weight = 1.24m,
        int ramGb = 8,
        IReadOnlyList<string>? colors = null,
        LaptopFeatures features = LaptopFeatures.TouchId,
        DateOnly? discontinued = null
    ) =>
        new (maker.Id, processor.Id, line, $"{line} {year}", new DateOnly(year, 3, 8), discontinued, screen, 2560, 1664, weight, ramGb * 1024,
            262_144, StorageType.Ssd, 18m, colors ?? ["Silver"], features);

    public static SaveLaptopSpecRequest SpecRequest(Manufacturer maker, Processor processor, DateOnly? discontinued = null, IReadOnlyList<string>? colors = null) =>
        new (maker.Id, processor.Id, ProductLine.MacBookAir, "MacBook Air (13-inch, M3, 2024)", new DateOnly(2024, 3, 8), discontinued, 13.6m,
            2560, 1664, 1.24m, 8192, 262_144, StorageType.Ssd, 18m, colors ?? ["Midnight"], [LaptopFeatures.TouchId, LaptopFeatures.MagSafe]);

    public static Tag NewTag(string name = "fuse-box") => new (Guid.NewGuid(), name, null, null);
}
