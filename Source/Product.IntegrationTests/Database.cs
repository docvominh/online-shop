using System.Reflection;

using Microsoft.EntityFrameworkCore;

using Product.Api;

using Shared.Database;

using Testcontainers.PostgreSql;

namespace Product.IntegrationTests;

// One PostgreSQL container for the test run (needs Docker), with Product.Database's real migrations and seed applied:
// the queries are checked against the SQL EF Core actually generates, not the in-memory provider.
[TestClass]
public static class Database
{
    private static PostgreSqlContainer container = null!;

    [AssemblyInitialize]
    public static async Task StartAsync(TestContext _)
    {
        container = new PostgreSqlBuilder("postgres:16").Build();
        await container.StartAsync();

        var result = DatabaseRunner.Upgrade(Assembly.Load("Product.Database"), container.GetConnectionString(), seed: true);

        if (!result.Successful)
        {
            throw new InvalidOperationException("Product.Database scripts failed.", result.Error);
        }
    }

    [AssemblyCleanup]
    public static async Task StopAsync() => await container.DisposeAsync();

    public static ProductDbContext NewDb() =>
        new (new DbContextOptionsBuilder<ProductDbContext>().UseNpgsql(container.GetConnectionString()).Options);
}
