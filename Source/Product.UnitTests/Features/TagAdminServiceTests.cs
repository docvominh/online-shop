using Microsoft.EntityFrameworkCore;

using Product.Api.Features.Manage;

using Shouldly;

using static Product.UnitTests.TestData;

namespace Product.UnitTests.Features;

[TestClass]
public sealed class TagAdminServiceTests
{
    private readonly Api.ProductDbContext db = NewDb();
    private TagAdminService sut = null!;

    [TestInitialize]
    public void SetUp() => sut = new TagAdminService(db);

    [TestMethod]
    public async Task CreateAsync_ShouldSaveTag()
    {
        // Arrange
        var request = new SaveTagRequest(" fuse-box ", "Fuse boxes", "/fuse-box");

        // Act
        var tag = await sut.CreateAsync(request, CancellationToken.None);

        // Assert
        (await db.Tags.SingleAsync()).ShouldSatisfyAllConditions(
            saved => saved.Id.ShouldBe(tag.Id),
            saved => saved.Name.ShouldBe("fuse-box"),
            saved => saved.Description.ShouldBe("Fuse boxes")
        );
    }

    [TestMethod]
    public async Task CreateAsync_ShouldReject_NameInUse()
    {
        // Arrange
        await sut.CreateAsync(new SaveTagRequest("fuse-box", null, null), CancellationToken.None);

        // Act
        var create = () => sut.CreateAsync(new SaveTagRequest("fuse-box", null, null), CancellationToken.None);

        // Assert
        await create.ShouldThrowAsync<ValidationException>();
        (await db.Tags.CountAsync()).ShouldBe(1);
    }

    [TestMethod]
    public async Task UpdateAsync_ShouldRename_AndAllowKeepingItsOwnName()
    {
        // Arrange
        var tag = await sut.CreateAsync(new SaveTagRequest("fuse-box", null, null), CancellationToken.None);

        // Act
        var updated = await sut.UpdateAsync(tag.Id, new SaveTagRequest("fuse-box", "Fuse boxes", null), CancellationToken.None);

        // Assert
        updated.ShouldNotBeNull();
        (await db.Tags.SingleAsync()).Description.ShouldBe("Fuse boxes");
    }

    [TestMethod]
    public async Task UpdateAsync_ShouldReturnNull_ForUnknownTag()
    {
        // Arrange
        var id = Guid.NewGuid();

        // Act
        var updated = await sut.UpdateAsync(id, new SaveTagRequest("tool", null, null), CancellationToken.None);

        // Assert
        updated.ShouldBeNull();
    }
}
