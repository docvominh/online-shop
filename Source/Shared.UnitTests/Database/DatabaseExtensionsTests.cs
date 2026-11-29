using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

using Shared.Database;

using Shouldly;

namespace Shared.UnitTests.Database;

[TestClass]
public sealed class DatabaseExtensionsTests
{
    private const string Database = "Host=localhost;Database=test";

    [TestMethod]
    public void AddDatabase_ShouldUsePostgres_WithTheDatabaseConnectionString()
    {
        // Arrange
        var configuration = Configuration(("ConnectionStrings:Database", Database));

        // Act
        using var context = Resolve(configuration);

        // Assert
        context.Database.ProviderName.ShouldBe("Npgsql.EntityFrameworkCore.PostgreSQL");
        context.Database.GetConnectionString().ShouldBe(Database);
    }

    [TestMethod]
    public void AddDatabase_ShouldFail_WithoutTheDatabaseConnectionString()
    {
        // Arrange
        var configuration = Configuration();

        // Act
        var resolve = () => Resolve(configuration).Database.ProviderName;

        // Assert
        resolve.ShouldThrow<InvalidOperationException>().Message.ShouldContain("ConnectionStrings:Database");
    }

    [TestMethod]
    public void AddDatabase_ShouldRegisterTheDatabaseHealthCheck()
    {
        // Arrange
        var configuration = Configuration(("ConnectionStrings:Database", Database));

        // Act
        var options = new ServiceCollection()
            .AddDatabase<TestDbContext>(configuration)
            .BuildServiceProvider()
            .GetRequiredService<IOptions<HealthCheckServiceOptions>>()
            .Value;

        // Assert
        options.Registrations.ShouldHaveSingleItem().Name.ShouldBe(DatabaseExtensions.HealthCheckName);
    }

    // Resolving the context builds its options but does not connect to the database.
    private static TestDbContext Resolve(IConfiguration configuration) =>
        new ServiceCollection()
            .AddDatabase<TestDbContext>(configuration)
            .BuildServiceProvider()
            .GetRequiredService<TestDbContext>();

    private static IConfiguration Configuration(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => KeyValuePair.Create(v.Key, (string?)v.Value)))
            .Build();

    private sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options);
}
