using Microsoft.Extensions.DependencyInjection;

namespace Shared.Web;

public static class AuthenticationExtensions
{
    // Access tokens from Identity.Api. Authority (Identity.Api's URL, where the signing key is published) and audience are
    // read from Authentication:Schemes:Bearer; until they are set, every protected call answers 401.
    // Pair with app.UseAuthentication() and app.UseAuthorization().
    public static IServiceCollection AddAccessTokens(this IServiceCollection services)
    {
        services.AddAuthentication()
            .AddJwtBearer(options =>
                {
                    options.MapInboundClaims = false;
                    options.TokenValidationParameters.NameClaimType = "name";
                    options.TokenValidationParameters.RoleClaimType = "roles";
                }
            );

        return services.AddAuthorization();
    }
}
