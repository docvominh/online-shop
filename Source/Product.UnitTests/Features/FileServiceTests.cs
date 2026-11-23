using System.Text;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Product.Api;
using Product.Api.Domain;
using Product.Api.Features.Files;
using Product.Api.Features.Manage;

using Shouldly;

using static Product.UnitTests.TestData;

namespace Product.UnitTests.Features;

[TestClass]
public sealed class FileServiceTests
{
    private readonly ProductDbContext db = NewDb();
    private readonly Mock<IFileStorage> storage = new ();
    private readonly Guid productId = Guid.NewGuid();
    private FileService sut = null!;

    [TestInitialize]
    public void SetUp() =>
        sut = new FileService(db, storage.Object, Options.Create(new StorageOptions { PublicUrl = "/devstoreaccount1/" }), new FakeTimeProvider(Now));

    [TestMethod]
    public async Task UploadAsync_ShouldStoreFiles_AndReturnTheirPublicUrls()
    {
        // Arrange
        UploadFile[] files = [File("Fuse Box (front).PNG", "image/png"), File("datasheet.pdf", "application/pdf")];

        // Act
        var uploaded = await sut.UploadAsync(productId, files, CancellationToken.None);

        // Assert
        uploaded.Select(f => f.Name).ShouldBe(["Fuse Box (front).PNG", "datasheet.pdf"]);
        uploaded[0].Url.ShouldStartWith("/devstoreaccount1/product/");
        uploaded[0].Url.ShouldEndWith("/Fuse-Box--front-.PNG");
        uploaded[0].Size.ShouldBe(4);
        storage.Verify(s => s.UploadAsync(It.Is<string>(name => name.EndsWith("/Fuse-Box--front-.PNG")), It.IsAny<Stream>(), "image/png", It.IsAny<CancellationToken>()));
        (await db.ProductFiles.CountAsync(f => f.ProductId == productId)).ShouldBe(2);
    }

    [TestMethod]
    [DataRow("logo.svg", "image/svg+xml")]
    [DataRow("page.html", "text/html")]
    public async Task UploadAsync_ShouldRejectOtherTypes_BeforeUploadingAnything(string name, string contentType)
    {
        // Arrange
        UploadFile[] files = [File("fuse.png", "image/png"), File(name, contentType)];

        // Act
        var upload = () => sut.UploadAsync(productId, files, CancellationToken.None);

        // Assert
        var error = await upload.ShouldThrowAsync<ValidationException>();
        error.Field.ShouldBe(FileService.FilesField);
        error.Message.ShouldBe($"{name} is not an image (JPEG, PNG, GIF, WebP) or PDF.");
        storage.VerifyNoOtherCalls();
        (await db.ProductFiles.AnyAsync()).ShouldBeFalse();
    }

    [TestMethod]
    public async Task UploadAsync_ShouldReject_NoFiles()
    {
        // Arrange
        UploadFile[] files = [];

        // Act
        var upload = () => sut.UploadAsync(productId, files, CancellationToken.None);

        // Assert
        (await upload.ShouldThrowAsync<ValidationException>()).Message.ShouldBe("Choose a file to upload.");
    }

    [TestMethod]
    public async Task UploadAsync_ShouldKeepOnlyTheFileName_FromAPath()
    {
        // Arrange
        UploadFile[] files = [File("../../etc/fuse.png", "image/png")];

        // Act
        var uploaded = await sut.UploadAsync(null, files, CancellationToken.None);

        // Assert
        uploaded.ShouldHaveSingleItem().Name.ShouldBe("fuse.png");
        uploaded[0].Url.ShouldNotContain("..");
    }

    [TestMethod]
    public async Task GetByProductAsync_ShouldListOnlyThatProductsFiles_OldestFirst()
    {
        // Arrange
        await sut.UploadAsync(productId, [File("a.png", "image/png")], CancellationToken.None);
        await sut.UploadAsync(Guid.NewGuid(), [File("other.png", "image/png")], CancellationToken.None);
        await sut.UploadAsync(null, [File("unlinked.png", "image/png")], CancellationToken.None);

        // Act
        var files = await sut.GetByProductAsync(productId, CancellationToken.None);

        // Assert
        files.ShouldHaveSingleItem().Name.ShouldBe("a.png");
    }

    [TestMethod]
    public async Task DeleteAsync_ShouldRemoveBlobAndRow()
    {
        // Arrange
        var file = (await sut.UploadAsync(productId, [File("a.png", "image/png")], CancellationToken.None)).Single();
        var blobName = (await db.ProductFiles.SingleAsync()).BlobName;

        // Act
        var deleted = await sut.DeleteAsync(file.Id, CancellationToken.None);

        // Assert
        deleted.ShouldBeTrue();
        storage.Verify(s => s.DeleteAsync(blobName, It.IsAny<CancellationToken>()));
        (await db.ProductFiles.AnyAsync()).ShouldBeFalse();
    }

    [TestMethod]
    public async Task DeleteAsync_ShouldReturnFalse_ForUnknownFile()
    {
        // Arrange
        var unknown = Guid.NewGuid();

        // Act
        var deleted = await sut.DeleteAsync(unknown, CancellationToken.None);

        // Assert
        deleted.ShouldBeFalse();
        storage.VerifyNoOtherCalls();
    }

    [TestMethod]
    public void LinkTo_ShouldNotMoveAFileToAnotherProduct()
    {
        // Arrange
        var file = new ProductFile(Guid.NewGuid(), productId, "a.png", "a/a.png", "/product/a/a.png", "image/png", 1, Now);

        // Act
        file.LinkTo(Guid.NewGuid());

        // Assert
        file.ProductId.ShouldBe(productId);
    }

    private static UploadFile File(string name, string contentType) => new (name, contentType, 4, new MemoryStream(Encoding.UTF8.GetBytes("data")));
}
