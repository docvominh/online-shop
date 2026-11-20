using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Web;

public static class CorsExtensions
{
    // Default CORS policy for browser origins allowed to call the Api directly, e.g. the Store's dev server.
    // Pair with app.UseCors().
    //   Cors:AllowedOrigins  e.g. ["https://localhost:4200"]; none set means no cross-origin calls are allowed.
    public static IServiceCollection AddConfiguredCors(this IServiceCollection services, IConfiguration configuration) =>
        services.AddCors(options => options.AddDefaultPolicy(policy => policy
            .WithOrigins(configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [])
            .AllowAnyHeader()
            .AllowAnyMethod()));
}
