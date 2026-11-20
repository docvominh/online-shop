using Identity.Api.Domain;

using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Identity.Api;

// ASP.NET Core Identity tables (AspNetUsers, AspNetRoles, ...) plus RefreshTokens.
public sealed class UserDbContext(DbContextOptions<UserDbContext> options) : IdentityDbContext<AppUser>(options)
{
    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<AppUser>(user =>
            {
                user.Property(x => x.FirstName).HasMaxLength(256);
                user.Property(x => x.LastName).HasMaxLength(256);
                user.Property(x => x.DisplayName).HasMaxLength(256);
            }
        );

        builder.Entity<RefreshToken>(token =>
            {
                token.ToTable("RefreshTokens");
                token.HasKey(x => x.Id);
                token.Property(x => x.Id).ValueGeneratedNever();
                token.Property(x => x.TokenHash).HasMaxLength(64);
                token.HasIndex(x => x.TokenHash).IsUnique();
                token.Property(x => x.ReplacedByTokenHash).HasMaxLength(64);
                token.Property(x => x.RevokedAt).IsConcurrencyToken();
                token.HasOne<AppUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
            }
        );
    }
}
