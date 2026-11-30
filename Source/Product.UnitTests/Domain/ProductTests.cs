using Shouldly;

using static Product.UnitTests.TestData;

namespace Product.UnitTests.Domain;

[TestClass]
public sealed class ProductTests
{
    [TestMethod]
    public void Constructor_ShouldRecordFirstPublication()
    {
        // Arrange
        var details = Details(published: true, url: " Fuse-Box-12 ");

        // Act
        var product = new Api.Domain.Product(Guid.NewGuid(), details, [NewTag()], "admin", Now);

        // Assert
        product.PublishedOn.ShouldBe(Now);
        product.PublishedBy.ShouldBe("admin");
        product.CreatedBy.ShouldBe("admin");
        product.FriendlyUrl.ShouldBe("fuse-box-12");
    }

    [TestMethod]
    public void Constructor_ShouldLeavePublicationEmpty_ForDraft()
    {
        // Arrange
        var details = Details(published: false);

        // Act
        var product = new Api.Domain.Product(Guid.NewGuid(), details, [NewTag()], "admin", Now);

        // Assert
        product.PublishedOn.ShouldBeNull();
        product.PublishedBy.ShouldBeNull();
    }

    [TestMethod]
    public void Update_ShouldKeepFirstPublication_WhenRepublished()
    {
        // Arrange
        var product = new Api.Domain.Product(Guid.NewGuid(), Details(published: true), [NewTag()], "admin", Now);
        product.Update(Details(published: false), [NewTag()], "editor", Now.AddDays(1));

        // Act
        product.Update(Details(published: true), [NewTag()], "editor", Now.AddDays(2));

        // Assert
        product.PublishedOn.ShouldBe(Now);
        product.PublishedBy.ShouldBe("admin");
        product.ModifiedBy.ShouldBe("editor");
        product.ModifiedOn.ShouldBe(Now.AddDays(2));
    }

    [TestMethod]
    [DataRow(null, 100)]
    [DataRow(80, 80)]
    public void UnitPrice_ShouldBeDiscountedPrice_WhenThereIsOne(int? discounted, int expected)
    {
        // Arrange
        var details = Details(price: 100m, discounted: discounted);

        // Act
        var product = new Api.Domain.Product(Guid.NewGuid(), details, [NewTag()], "admin", Now);

        // Assert
        product.UnitPrice.ShouldBe(expected);
    }

    [TestMethod]
    public void Constructor_ShouldReject_ProductWithoutTags()
    {
        // Arrange
        var details = Details();

        // Act
        var create = () => new Api.Domain.Product(Guid.NewGuid(), details, [], "admin", Now);

        // Assert
        create.ShouldThrow<ArgumentException>();
    }

    [TestMethod]
    public void Constructor_ShouldReject_DiscountAbovePrice()
    {
        // Arrange
        var details = Details(price: 100m, discounted: 120m);

        // Act
        var create = () => new Api.Domain.Product(Guid.NewGuid(), details, [NewTag()], "admin", Now);

        // Assert
        create.ShouldThrow<ArgumentException>();
    }

    [TestMethod]
    [DataRow(" Photo: Jane · CC0 ", "Photo: Jane · CC0")]
    [DataRow("   ", null)]
    [DataRow(null, null)]
    public void Constructor_ShouldKeepATrimmedImageCredit_OrNone(string? credit, string? expected)
    {
        // Arrange
        var details = Details() with { ImageCredit = credit };

        // Act
        var product = new Api.Domain.Product(Guid.NewGuid(), details, [NewTag()], "admin", Now);

        // Assert
        product.ImageCredit.ShouldBe(expected);
    }
}
