using Azure;
using Azure.Storage.Blobs;

using Microsoft.Extensions.Diagnostics.HealthChecks;

using Moq;

using Product.Api.Features.Files;

using Shouldly;

namespace Product.UnitTests.Features;

[TestClass]
public sealed class BlobStorageHealthCheckTests
{
    private readonly Mock<BlobServiceClient> blobs = new ();
    private readonly Mock<BlobContainerClient> container = new ();

    [TestInitialize]
    public void SetUp() => blobs.Setup(b => b.GetBlobContainerClient(BlobFileStorage.Container)).Returns(container.Object);

    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task CheckHealthAsync_ShouldBeHealthy_WhenBlobStorageAnswers_WhetherOrNotTheContainerExists(bool exists)
    {
        // Arrange
        container.Setup(c => c.ExistsAsync(It.IsAny<CancellationToken>())).ReturnsAsync(Response.FromValue(exists, Mock.Of<Response>()));

        // Act
        var result = await new BlobStorageHealthCheck(blobs.Object).CheckHealthAsync(new HealthCheckContext());

        // Assert
        result.Status.ShouldBe(HealthStatus.Healthy);
    }

    [TestMethod]
    public async Task CheckHealthAsync_ShouldBeUnhealthy_WhenBlobStorageCannotBeReached()
    {
        // Arrange
        container.Setup(c => c.ExistsAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new RequestFailedException("connection refused"));

        // Act
        var result = await new BlobStorageHealthCheck(blobs.Object).CheckHealthAsync(new HealthCheckContext());

        // Assert
        result.Status.ShouldBe(HealthStatus.Unhealthy);
    }
}
