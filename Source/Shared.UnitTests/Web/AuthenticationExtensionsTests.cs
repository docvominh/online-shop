using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Shared.Web;

using Shouldly;

namespace Shared.UnitTests.Web;

[TestClass]
public sealed class AuthenticationExtensionsTests
{
    [TestMethod]
    public void AddAccessTokens_ShouldReadNameAndRolesClaims_AsIdentityApiIssuesThem()
    {
        // Arrange
        var services = new ServiceCollection().AddLogging().AddAccessTokens().BuildServiceProvider();

        // Act
        var options = services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);

        // Assert
        options.MapInboundClaims.ShouldBeFalse();
        options.TokenValidationParameters.NameClaimType.ShouldBe("name");
        options.TokenValidationParameters.RoleClaimType.ShouldBe("roles");
    }

    [TestMethod]
    public async Task AddAccessTokens_ShouldMakeBearerTheDefaultScheme()
    {
        // Arrange
        var services = new ServiceCollection().AddLogging().AddAccessTokens().BuildServiceProvider();

        // Act
        var scheme = await services.GetRequiredService<IAuthenticationSchemeProvider>().GetDefaultAuthenticateSchemeAsync();

        // Assert
        scheme.ShouldNotBeNull();
        scheme.Name.ShouldBe(JwtBearerDefaults.AuthenticationScheme);
    }

    [TestMethod]
    public void AddAccessTokens_ShouldNotTrustTokens_WithoutConfiguredAuthority()
    {
        // Arrange
        var services = new ServiceCollection().AddLogging().AddAccessTokens().BuildServiceProvider();

        // Act
        var options = services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>().Get(JwtBearerDefaults.AuthenticationScheme);

        // Assert
        options.Authority.ShouldBeNull();
        options.TokenValidationParameters.IssuerSigningKey.ShouldBeNull();
    }
}
