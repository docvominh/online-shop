using DbUp.Engine.Output;

using Moq;

using Shared.Database;

using Shouldly;

namespace Shared.UnitTests.Database;

[TestClass]
public sealed class TargetDatabaseLogTests
{
    private const string ConnectionString = "Host=localhost;Port=5432;Database=product_db;Username=postgres;Password=secret";

    [TestMethod]
    public void LogDebug_ShouldLogTargetDatabase_InsteadOfMaster()
    {
        // Arrange
        var inner = new Mock<IUpgradeLog>();
        string? logged = null;
        inner.Setup(l => l.LogDebug(It.IsAny<string>(), It.IsAny<object[]>()))
            .Callback<string, object[]>((format, args) => logged = string.Format(format, args));
        var log = new TargetDatabaseLog(ConnectionString, inner.Object);

        // Act
        log.LogDebug("Master ConnectionString => {0}", "Host=localhost;Database=postgres");

        // Assert
        logged.ShouldNotBeNull();
        logged.ShouldContain("Database=product_db");
        logged.ShouldNotContain("Database=postgres");
        logged.ShouldNotContain("secret");
    }

    [TestMethod]
    public void LogDebug_ShouldPassThroughOtherMessages()
    {
        // Arrange
        var inner = new Mock<IUpgradeLog>();
        var log = new TargetDatabaseLog(ConnectionString, inner.Object);

        // Act
        log.LogDebug("Created database {0}", "product_db");

        // Assert
        inner.Verify(l => l.LogDebug("Created database {0}", It.Is<object[]>(a => (string)a[0] == "product_db")), Times.Once);
    }
}
