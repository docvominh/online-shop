using MassTransit;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Product.Api;
using Product.Api.Domain;
using Product.Api.Features.Files;
using Product.Api.Features.Manage;

using Shared.Contracts;

using Shouldly;

using static Product.UnitTests.TestData;

namespace Product.UnitTests.Features;

[TestClass]
public sealed class ProductAdminServiceTests
{
    private readonly ProductDbContext db = NewDb();
    private readonly Mock<IPublishEndpoint> publishEndpoint = new ();
    private readonly Tag fuseBox = NewTag("fuse-box");
    private ProductAdminService sut = null!;

    [TestInitialize]
    public async Task SetUpAsync()
    {
        db.Tags.Add(fuseBox);
        await db.SaveChangesAsync();
        var time = new FakeTimeProvider(Now);
        var files = new FileService(db, Mock.Of<IFileStorage>(), Options.Create(new StorageOptions()), time);
        sut = new ProductAdminService(db, publishEndpoint.Object, time, files);
    }

    [TestMethod]
    public async Task CreateAsync_ShouldSaveProduct_AndTellOrderItsPrice()
    {
        // Arrange
        var request = Request([fuseBox.Id], price: 100m, discounted: 80m);

        // Act
        var product = await sut.CreateAsync(request, "admin", CancellationToken.None);

        // Assert
        var saved = await db.Products.AsNoTracking().SingleAsync();
        saved.Id.ShouldBe(product.Id);
        saved.CreatedBy.ShouldBe("admin");
        saved.PublishedOn.ShouldBe(Now);
        saved.Tags.Single().Name.ShouldBe("fuse-box");
        publishEndpoint.Verify(
            p => p.Publish(new ProductUpdated(product.Id, "Fuse box 12 way", 80m, "fuse-box-12", "https://img/fuse.png", false, true), It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [TestMethod]
    public async Task CreateAsync_ShouldReject_UrlAlreadyInUse()
    {
        // Arrange
        await sut.CreateAsync(Request([fuseBox.Id], url: "fuse-box-12"), "admin", CancellationToken.None);
        publishEndpoint.Invocations.Clear();

        // Act
        var create = () => sut.CreateAsync(Request([fuseBox.Id], url: "Fuse-Box-12"), "admin", CancellationToken.None);

        // Assert
        (await create.ShouldThrowAsync<ValidationException>()).Field.ShouldBe(nameof(SaveProductRequest.FriendlyUrl));
        (await db.Products.CountAsync()).ShouldBe(1);
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task CreateAsync_ShouldReject_UnknownTag()
    {
        // Arrange
        var request = Request([fuseBox.Id, Guid.NewGuid()]);

        // Act
        var create = () => sut.CreateAsync(request, "admin", CancellationToken.None);

        // Assert
        (await create.ShouldThrowAsync<ValidationException>()).Field.ShouldBe(nameof(SaveProductRequest.SelectedTagIds));
        (await db.Products.AnyAsync()).ShouldBeFalse();
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task CreateAsync_ShouldReject_DiscountAbovePrice()
    {
        // Arrange
        var request = Request([fuseBox.Id], price: 100m, discounted: 150m);

        // Act
        var create = () => sut.CreateAsync(request, "admin", CancellationToken.None);

        // Assert
        (await create.ShouldThrowAsync<ValidationException>()).Field.ShouldBe(nameof(SaveProductRequest.PriceDiscounted));
    }

    [TestMethod]
    public async Task UpdateAsync_ShouldChangeProduct_AndTellOrderTheNewPrice()
    {
        // Arrange
        var product = await sut.CreateAsync(Request([fuseBox.Id], price: 100m), "admin", CancellationToken.None);

        // Act
        var updated = await sut.UpdateAsync(product.Id, Request([fuseBox.Id], price: 120m), "editor", CancellationToken.None);

        // Assert
        updated.ShouldNotBeNull();
        var saved = await db.Products.AsNoTracking().SingleAsync();
        saved.Price.ShouldBe(120m);
        saved.ModifiedBy.ShouldBe("editor");
        publishEndpoint.Verify(p => p.Publish(new ProductUpdated(product.Id, "Fuse box 12 way", 120m, "fuse-box-12", "https://img/fuse.png", false, true), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task UpdateAsync_ShouldReturnNull_ForUnknownProduct()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Act
        var updated = await sut.UpdateAsync(id, Request([fuseBox.Id]), "editor", CancellationToken.None);

        // Assert
        updated.ShouldBeNull();
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task CreateAsync_ShouldLinkFilesUploadedWhileCreating_ButNotOtherProductsFiles()
    {
        // Arrange
        var otherProduct = Guid.NewGuid();
        var uploaded = new ProductFile(Guid.NewGuid(), null, "fuse.png", "a/fuse.png", "/product/a/fuse.png", "image/png", 10, Now);
        var someoneElses = new ProductFile(Guid.NewGuid(), otherProduct, "box.png", "b/box.png", "/product/b/box.png", "image/png", 10, Now);
        db.ProductFiles.AddRange(uploaded, someoneElses);
        await db.SaveChangesAsync();

        // Act
        var product = await sut.CreateAsync(Request([fuseBox.Id]) with { FileIds = [uploaded.Id, someoneElses.Id] }, "admin", CancellationToken.None);

        // Assert
        (await db.ProductFiles.AsNoTracking().SingleAsync(f => f.Id == uploaded.Id)).ProductId.ShouldBe(product.Id);
        (await db.ProductFiles.AsNoTracking().SingleAsync(f => f.Id == someoneElses.Id)).ProductId.ShouldBe(otherProduct);
    }
}
