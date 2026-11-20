using System.Reflection;

using Identity.Api.Features.Auth;
using Identity.Api.Features.Keys;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

using Shouldly;

namespace Identity.UnitTests.Features;

[TestClass]
public sealed class TokenTests
{
    [TestMethod]
    public async Task AccessToken_ShouldCarryShortClaims_AndValidateWithThePublishedKey()
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync(role: "Admin");
        var session = await host.Auth.LoginAsync(new LoginRequest("jo@shop.test", TestHost.Password), CancellationToken.None);

        // Act
        var result = await Validate(session.Response.AccessToken, PublishedKey(), host.Time.GetUtcNow());

        // Assert
        result.IsValid.ShouldBeTrue();
        result.Claims["email"].ShouldBe("jo@shop.test");
        result.Claims["name"].ShouldBe("Jo Bloggs");
        result.Claims["roles"].ShouldBe("Admin");
        result.Claims["sub"].ShouldNotBeNull();
    }

    [TestMethod]
    public async Task AccessToken_ShouldNotValidate_WithAnotherKeyOrAfterItExpires()
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync();
        var token = (await host.Auth.LoginAsync(new LoginRequest("jo@shop.test", TestHost.Password), CancellationToken.None)).Response.AccessToken;
        var otherKey = new SigningKey(System.Security.Cryptography.RSA.Create(2048)).ValidationKey;

        // Act
        var wrongKey = await Validate(token, otherKey, host.Time.GetUtcNow());
        var expired = await Validate(token, PublishedKey(), host.Time.GetUtcNow().AddMinutes(16));

        // Assert
        wrongKey.IsValid.ShouldBeFalse();
        expired.IsValid.ShouldBeFalse();
    }

    [TestMethod]
    public void Discovery_ShouldPointServicesAtTheJwks_WithoutThePrivateKey()
    {
        // Arrange
        KeysController controller = new (TestHost.SigningKey, Options.Create(new JwtOptions { Issuer = "https://identity.test/", Audience = "online-shop" }));

        // Act
        var configuration = (Dictionary<string, object>)controller.Configuration();
        var keys = System.Text.Json.JsonSerializer.Serialize(controller.Keys());

        // Assert
        configuration["issuer"].ShouldBe("https://identity.test");
        configuration["jwks_uri"].ShouldBe("https://identity.test/.well-known/jwks.json");
        keys.ShouldContain(TestHost.SigningKey.PublicKey.Kid);
        keys.ShouldNotContain("\"D\"");
        keys.ShouldNotContain("\"P\"");
    }

    [TestMethod]
    public void OnlyRevoke_ShouldRequireASignedInUser()
    {
        // Arrange
        var actions = typeof(AuthController).GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly);

        // Act
        var authorized = actions.Where(action => action.GetCustomAttribute<AuthorizeAttribute>() is not null).Select(action => action.Name);

        // Assert
        authorized.ShouldBe([nameof(AuthController.Revoke)]);
        typeof(AuthController).GetCustomAttribute<AuthorizeAttribute>().ShouldBeNull();
    }

    // What Product.Api builds from /.well-known/jwks.json: only n and e.
    private static JsonWebKey PublishedKey()
    {
        var jwk = TestHost.SigningKey.PublicKey;
        return new JsonWebKey { Kty = jwk.Kty, Kid = jwk.Kid, N = jwk.N, E = jwk.E };
    }

    private static Task<TokenValidationResult> Validate(string token, SecurityKey key, DateTimeOffset now) =>
        new JsonWebTokenHandler().ValidateTokenAsync(token, new TokenValidationParameters
            {
                ValidIssuer = "https://identity.test",
                ValidAudience = "online-shop",
                IssuerSigningKey = key,
                ClockSkew = TimeSpan.Zero,
                LifetimeValidator = (notBefore, expires, _, _) => notBefore <= now.UtcDateTime && now.UtcDateTime < expires
            }
        );
}
