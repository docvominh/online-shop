using Product.Api;
using Product.Api.Domain;
using Product.Api.Features.Catalog;

using Shouldly;

using static Product.UnitTests.TestData;

namespace Product.UnitTests.Features;

[TestClass]
public sealed class CatalogServiceTests
{
    private readonly ProductDbContext db = NewDb();
    private readonly Tag fuseBox = NewTag("fuse-box");
    private readonly Tag tool = NewTag("tool");
    private CatalogService sut = null!;

    [TestInitialize]
    public async Task SetUpAsync()
    {
        db.Products.AddRange(
            new Api.Domain.Product(Guid.NewGuid(), Details("Fuse box 12 way", "fuse-box-12", shortDescription: "Metal enclosure",
                description: "**Heavy** duty"), [fuseBox], "admin", Now),
            new Api.Domain.Product(Guid.NewGuid(), Details("Fuse box 6 way", "fuse-box-6"), [fuseBox], "admin", Now.AddDays(1)),
            new Api.Domain.Product(Guid.NewGuid(), Details("Crimping tool", "crimping-tool"), [tool], "admin", Now.AddDays(2)),
            new Api.Domain.Product(Guid.NewGuid(), Details("Draft fuse box", "draft-fuse-box", published: false), [fuseBox], "admin", Now)
        );
        db.Stocks.Add(new ProductStock(db.Products.Local.Single(p => p.FriendlyUrl == "fuse-box-12").Id, 4, Now));
        await db.SaveChangesAsync();
        sut = new CatalogService(db);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldListPublishedProducts_InStockFirstThenNewest()
    {
        // Arrange
        string? search = null;

        // Act
        var products = await sut.SearchAsync(search, null, CancellationToken.None);

        // Assert
        products.Select(p => p.FriendlyUrl).ShouldBe(["fuse-box-12", "crimping-tool", "fuse-box-6"]);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldListProductsInStock_NewestFirst()
    {
        // Arrange
        db.Stocks.Add(new ProductStock(ProductId("fuse-box-6"), 2, Now));
        await db.SaveChangesAsync();

        // Act
        var products = await sut.SearchAsync(null, null, CancellationToken.None);

        // Assert
        products.Select(p => p.FriendlyUrl).ShouldBe(["fuse-box-6", "fuse-box-12", "crimping-tool"]);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldNotCountZeroAvailableAsInStock()
    {
        // Arrange
        db.Stocks.Add(new ProductStock(ProductId("crimping-tool"), 0, Now));
        await db.SaveChangesAsync();

        // Act
        var products = await sut.SearchAsync(null, null, CancellationToken.None);

        // Assert
        products.Select(p => p.FriendlyUrl).ShouldBe(["fuse-box-12", "crimping-tool", "fuse-box-6"]);
        products.Single(p => p.FriendlyUrl == "crimping-tool").Available.ShouldBe(0);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldKeepAnOlderProductInStock_WhenNewerOnesFillTheLimit()
    {
        // Arrange
        for (var i = 0; i < 60; i++)
        {
            db.Products.Add(new Api.Domain.Product(Guid.NewGuid(), Details($"Busbar {i}", $"busbar-{i}"), [tool], "admin", Now.AddDays(10 + i)));
        }

        await db.SaveChangesAsync();

        // Act
        var products = await sut.SearchAsync(null, null, CancellationToken.None);

        // Assert
        products.Count.ShouldBe(48);
        products[0].FriendlyUrl.ShouldBe("fuse-box-12");
        products.ShouldNotContain(p => p.FriendlyUrl == "crimping-tool");
    }

    private Guid ProductId(string url) => db.Products.Local.Single(p => p.FriendlyUrl == url).Id;

    [TestMethod]
    public async Task SearchAsync_ShouldMatchEveryWord_InNameOrShortDescription()
    {
        // Arrange
        var search = " fuse  metal ";

        // Act
        var products = await sut.SearchAsync(search, null, CancellationToken.None);

        // Assert
        products.Single().FriendlyUrl.ShouldBe("fuse-box-12");
    }

    [TestMethod]
    public async Task SearchAsync_ShouldIgnoreCase()
    {
        // Arrange
        var search = "CRIMPING";

        // Act
        var products = await sut.SearchAsync(search, null, CancellationToken.None);

        // Assert
        products.Single().FriendlyUrl.ShouldBe("crimping-tool");
    }

    [TestMethod]
    public async Task SearchAsync_ShouldNotTreatWildcardsAsPatterns()
    {
        // Arrange
        var search = "%";

        // Act
        var products = await sut.SearchAsync(search, null, CancellationToken.None);

        // Assert
        products.ShouldBeEmpty();
    }

    [TestMethod]
    public async Task SearchAsync_ShouldFilterByTag()
    {
        // Arrange
        var tag = "tool";

        // Act
        var products = await sut.SearchAsync(null, tag, CancellationToken.None);

        // Assert
        products.Single().FriendlyUrl.ShouldBe("crimping-tool");
    }

    [TestMethod]
    public async Task GetAsync_ShouldRenderDescriptionAsHtml()
    {
        // Arrange
        var url = "Fuse-Box-12";

        // Act
        var product = await sut.GetAsync(url, false, CancellationToken.None);

        // Assert
        product.ShouldNotBeNull();
        product.DescriptionHtml.ShouldBe("<p><strong>Heavy</strong> duty</p>\n");
        product.Tags.ShouldBe(["fuse-box"]);
        product.Draft.ShouldBeFalse();
    }

    [TestMethod]
    public async Task GetAsync_ShouldReturnDraft_WhenDraftsAreIncluded()
    {
        // Arrange
        const bool includeDrafts = true;

        // Act
        var draft = await sut.GetAsync("draft-fuse-box", includeDrafts, CancellationToken.None);
        var published = await sut.GetAsync("fuse-box-12", includeDrafts, CancellationToken.None);

        // Assert
        draft.ShouldNotBeNull();
        draft.Draft.ShouldBeTrue();
        published!.Draft.ShouldBeFalse();
    }

    [TestMethod]
    [DataRow("draft-fuse-box")]
    [DataRow("no-such-product")]
    public async Task GetAsync_ShouldReturnNull_ForUnpublishedOrUnknownProduct(string url)
    {
        // Arrange
        var cancellationToken = CancellationToken.None;

        // Act
        var product = await sut.GetAsync(url, false, cancellationToken);

        // Assert
        product.ShouldBeNull();
    }

    [TestMethod]
    public void PublicResponses_ShouldNotExposePartnerPrice()
    {
        // Arrange
        Type[] publicTypes = [typeof(ProductSummary), typeof(ProductDetail)];

        // Act
        var properties = publicTypes.SelectMany(type => type.GetProperties()).Select(property => property.Name);

        // Assert
        properties.ShouldNotContain(nameof(Api.Domain.Product.PricePartner));
    }

    [TestMethod]
    public async Task SearchAsync_ShouldReturnAvailableUnits_AndZeroWithoutStock()
    {
        // Arrange
        var search = "fuse box";

        // Act
        var products = await sut.SearchAsync(search, null, CancellationToken.None);

        // Assert
        products.Select(p => (p.FriendlyUrl, p.Available)).ShouldBe([("fuse-box-12", 4), ("fuse-box-6", 0)]);
    }

    [TestMethod]
    public async Task GetAsync_ShouldReturnAvailableUnits()
    {
        // Arrange
        var url = "fuse-box-12";

        // Act
        var product = await sut.GetAsync(url, false, CancellationToken.None);

        // Assert
        product.ShouldNotBeNull().Available.ShouldBe(4);
    }

    [TestMethod]
    public async Task GetAsync_ShouldReturnZeroAvailable_WithoutStock()
    {
        // Arrange
        var url = "crimping-tool";

        // Act
        var product = await sut.GetAsync(url, false, CancellationToken.None);

        // Assert
        product.ShouldNotBeNull().Available.ShouldBe(0);
    }

    [TestMethod]
    public async Task GetAsync_ShouldRenderTheImageCreditAsHtml_OrNone()
    {
        // Arrange
        db.Products.Add(new Api.Domain.Product(Guid.NewGuid(), Details("Laptop", "laptop-1") with { ImageCredit = "Photo: [Jane](https://x.org/f) · CC0" },
            [NewTag("laptop")], "admin", Now));
        await db.SaveChangesAsync();

        // Act
        var credited = await sut.GetAsync("laptop-1", false, CancellationToken.None);
        var uncredited = await sut.GetAsync("fuse-box-12", false, CancellationToken.None);

        // Assert
        credited!.ImageCreditHtml.ShouldBe("<p>Photo: <a href=\"https://x.org/f\">Jane</a> · CC0</p>\n");
        uncredited!.ImageCreditHtml.ShouldBeNull();
    }
}
