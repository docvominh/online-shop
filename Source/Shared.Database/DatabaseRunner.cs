using System.Reflection;

using DbUp;

using Microsoft.Extensions.Configuration;

namespace Shared.Database;

// Runs the embedded SQL scripts of a *.Database project:
//   Migrations/*.sql  always
//   Seed/*.sql        only with --seed (sample data for local development)
// Each script runs once; DbUp records it in dbo._SchemaVersions.
public static class DatabaseRunner
{
    public static int Run(Assembly scripts, string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Development";

        var connectionString = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", true)
            .AddJsonFile($"appsettings.{environment}.json", true)
            .AddEnvironmentVariables()
            .Build()
            .GetConnectionString("Database");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return Fail("Missing ConnectionStrings:Database. Set it in appsettings or the ConnectionStrings__Database environment variable.");
        }

        var seed = args.Contains("--seed");

        EnsureDatabase.For.SqlDatabase(connectionString);

        var result = DeployChanges.To
            .SqlDatabase(connectionString)
            .JournalToSqlTable("dbo", "_SchemaVersions")
            .WithScriptsEmbeddedInAssembly(scripts, name => name.Contains(".Migrations.") || (seed && name.Contains(".Seed.")))
            .WithTransactionPerScript()
            .LogToConsole()
            .Build()
            .PerformUpgrade();

        if (!result.Successful)
        {
            return Fail(result.Error.ToString());
        }

        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("Success!");
        Console.ResetColor();

        return 0;
    }

    private static int Fail(string message)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine(message);
        Console.ResetColor();

        return -1;
    }
}
