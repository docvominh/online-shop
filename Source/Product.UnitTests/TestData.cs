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
        string? description = null
    ) =>
        new (name, url, "https://img/fuse.png", shortDescription, description, ProductSize.Medium, price, discounted, 70m, published);

    public static SaveProductRequest Request(IReadOnlyList<Guid> tagIds, string url = "fuse-box-12", decimal price = 100m, decimal? discounted = null) =>
        new ("Fuse box 12 way", url, "https://img/fuse.png", null, null, ProductSize.Medium, price, discounted, 70m, true, tagIds);

    public static Tag NewTag(string name = "fuse-box") => new (Guid.NewGuid(), name, null, null);
}
