using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Database;

public static class DatabaseExtensions
{
    public const string HealthCheckName = "database";

    // Registers the service's DbContext on its PostgreSQL database (ConnectionStrings:Database), and a "database" health
    // check that connects to it (/health/ready).
    public static IServiceCollection AddDatabase<TDbContext>(this IServiceCollection services, IConfiguration configuration)
        where TDbContext : DbContext
    {
        services.AddDbContext<TDbContext>(options => options.UseNpgsql(
                configuration.GetConnectionString("Database")
                ?? throw new InvalidOperationException("Set ConnectionStrings:Database.")
            )
        );
        services.AddHealthChecks().AddDbContextCheck<TDbContext>(HealthCheckName);

        return services;
    }
}
