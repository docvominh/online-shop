using System.Security.Claims;

using Identity.Api.Domain;
using Identity.Api.Features.Keys;

using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Identity.Api.Features.Auth;

public interface ITokenService
{
    (string AccessToken, DateTimeOffset ExpiresAt) CreateAccessToken(AppUser user, IEnumerable<string> roles);
}

// Short claim names, as the other services read them (MapInboundClaims = false, name, roles).
public sealed class TokenService(SigningKey signingKey, IOptions<JwtOptions> options, TimeProvider time) : ITokenService
{
    public (string AccessToken, DateTimeOffset ExpiresAt) CreateAccessToken(AppUser user, IEnumerable<string> roles)
    {
        var jwt = options.Value;
        var now = time.GetUtcNow();
        var expiresAt = now.AddMinutes(jwt.AccessTokenMinutes);

        List<Claim> claims =
        [
            new (JwtRegisteredClaimNames.Sub, user.Id),
            new (JwtRegisteredClaimNames.Email, user.Email ?? ""),
            new (JwtRegisteredClaimNames.Name, user.DisplayName),
            .. roles.Select(role => new Claim("roles", role))
        ];

        var accessToken = new JsonWebTokenHandler().CreateToken(
            new SecurityTokenDescriptor
            {
                Subject = new ClaimsIdentity(claims),
                Issuer = jwt.Issuer.TrimEnd('/'),
                Audience = jwt.Audience,
                IssuedAt = now.UtcDateTime,
                NotBefore = now.UtcDateTime,
                Expires = expiresAt.UtcDateTime,
                SigningCredentials = signingKey.Credentials
            }
        );

        return (accessToken, expiresAt);
    }
}
