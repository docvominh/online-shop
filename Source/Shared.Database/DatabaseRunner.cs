using System.Reflection;

using DbUp;
using DbUp.Engine.Output;

using Microsoft.Extensions.Configuration;

using Shared.Configuration;

namespace Shared.Database;

// Runs the embedded SQL scripts of a *.Database project:
//   Migrations/*.sql  always
//   Seed/*.sql        only with --seed (sample data for local development)
// Each script runs once; DbUp records it in public."_SchemaVersions".
public static class DatabaseRunner
{
    public static int Run(Assembly scripts, string[] args)
    {
        var environment = Environment.GetEnvironmentVariable("DOTNET_ENVIRONMENT") ?? "Development";

        var configuration = new ConfigurationManager();
        configuration.SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", true)
            .AddJsonFile($"appsettings.{environment}.json", true)
            .AddEnvironmentVariables();
        // Prod: Order.Database reads Order--ConnectionStrings--Database from Key Vault (KeyVault__Uri).
        configuration.AddKeyVaultSecrets(scripts.GetName().Name!);
        var connectionString = configuration.GetConnectionString("Database");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return Fail("Missing ConnectionStrings:Database. Set it in appsettings or the ConnectionStrings__Database environment variable.");
        }

        var seed = args.Contains("--seed");

        EnsureDatabase.For.PostgresqlDatabase(connectionString, new TargetDatabaseLog(connectionString, new ConsoleUpgradeLog()));

        var result = DeployChanges.To
            .PostgresqlDatabase(connectionString)
            .JournalToPostgresqlTable("public", "_SchemaVersions")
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
