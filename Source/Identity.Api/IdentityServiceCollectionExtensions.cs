using Identity.Api.Domain;

using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api;

public static class IdentityServiceCollectionExtensions
{
    // The user store and its rules (on a UserDbContext registered by the caller), shared by Program and the tests so both
    // use the same Identity options.
    public static IServiceCollection AddUserStore(this IServiceCollection services)
    {
        services
            .AddIdentityCore<AppUser>(options =>
                {
                    options.SignIn.RequireConfirmedAccount = false;
                    options.User.RequireUniqueEmail = true;
                    options.Lockout.MaxFailedAccessAttempts = 5;
                    options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
                }
            )
            .AddRoles<IdentityRole>()
            .AddEntityFrameworkStores<UserDbContext>()
            .AddSignInManager()
            .AddDefaultTokenProviders();

        return services;
    }
}
