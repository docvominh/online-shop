using MassTransit;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Product.Api;
using Product.Api.Domain;
using Product.Api.Features.Files;
using Product.Api.Features.Manage;

using Shouldly;

namespace Product.IntegrationTests;

// Saving a laptop's spec (an owned entity in its own table) through PostgreSQL: insert, replace and remove. Test laptops
// are drafts, so the catalog tests running alongside never see them.
[TestClass]
public sealed class ProductAdminServiceTests
{
    private static readonly DateTimeOffset Now = new (2026, 11, 20, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid Apple = Md5Uuid("manufacturer:Apple");
    private static readonly Guid M4 = Md5Uuid("processor:Apple M4 (10-core)");
    private static readonly Guid M5 = Md5Uuid("processor:Apple M5 (10-core)");

    private static ProductAdminService Service(ProductDbContext db) =>
        new (db, Mock.Of<IPublishEndpoint>(), new FakeTimeProvider(Now), Mock.Of<IFileService>());

    [TestMethod]
    public async Task CreateAndUpdate_ShouldInsertReplaceAndRemoveTheSpec()
    {
        // Arrange
        var url = $"test-laptop-{Guid.NewGuid():N}";
        var tagId = await Database.NewDb().Tags.Where(t => t.Name == "laptop").Select(t => t.Id).SingleAsync();
        var created = await Service(Database.NewDb()).CreateAsync(Request(url, tagId, Spec(M4, ["Silver"])), "admin", CancellationToken.None);

        // Act
        await Service(Database.NewDb()).UpdateAsync(created.Id, Request(url, tagId, Spec(M5, ["Midnight", "Sky Blue"])), "admin", CancellationToken.None);
        var replaced = await Database.NewDb().Products.AsNoTracking().Include(p => p.Spec!.Processor).SingleAsync(p => p.Id == created.Id);
        await Service(Database.NewDb()).UpdateAsync(created.Id, Request(url, tagId, null), "admin", CancellationToken.None);
        var removed = await Database.NewDb().Products.AsNoTracking().SingleAsync(p => p.Id == created.Id);

        // Assert
        replaced.Spec.ShouldNotBeNull();
        replaced.Spec.Processor.Name.ShouldBe("Apple M5 (10-core)");
        replaced.Spec.Colors.ShouldBe(["Midnight", "Sky Blue"]);
        replaced.Spec.Features.ShouldBe(LaptopFeatures.TouchId | LaptopFeatures.MagSafe);
        removed.Spec.ShouldBeNull();
    }

    [TestMethod]
    public async Task CreateAsync_ShouldRejectAnUnknownProcessor()
    {
        // Arrange
        var tagId = await Database.NewDb().Tags.Where(t => t.Name == "laptop").Select(t => t.Id).SingleAsync();
        var request = Request($"test-laptop-{Guid.NewGuid():N}", tagId, Spec(Guid.NewGuid(), ["Silver"]));

        // Act
        var act = () => Service(Database.NewDb()).CreateAsync(request, "admin", CancellationToken.None);

        // Assert
        var error = await act.ShouldThrowAsync<ValidationException>();
        error.Field.ShouldBe("Spec.ProcessorId");
    }

    [TestMethod]
    public async Task GetProcessorsAsync_ShouldNameEachProcessorsManufacturer()
    {
        // Arrange
        var sut = Service(Database.NewDb());

        // Act
        var processors = await sut.GetProcessorsAsync(CancellationToken.None);

        // Assert
        processors.Count.ShouldBe(190);
        processors.ShouldContain(new ProcessorOption(Md5Uuid("processor:PowerPC G3 300 MHz"), "PowerPC G3 300 MHz", "IBM", CpuArchitecture.PowerPC));
    }

    private static SaveProductRequest Request(string url, Guid tagId, SaveLaptopSpecRequest? spec) =>
        new ("Test laptop", url, "https://img/laptop.png", null, null, ProductSize.Small, 1000m, null, null, false, [tagId], null, spec);

    private static SaveLaptopSpecRequest Spec(Guid processorId, IReadOnlyList<string> colors) =>
        new (Apple, processorId, ProductLine.MacBookAir, "Test laptop", new DateOnly(2026, 1, 1), null, 13.6m, 2560, 1664, 1.24m,
            16_384, 262_144, StorageType.Ssd, 18m, colors, [LaptopFeatures.TouchId, LaptopFeatures.MagSafe]);

    // The seed's ids: md5('<kind>:<name>')::uuid.
    private static Guid Md5Uuid(string value) =>
        Guid.Parse(Convert.ToHexString(System.Security.Cryptography.MD5.HashData(System.Text.Encoding.UTF8.GetBytes(value))));
}
