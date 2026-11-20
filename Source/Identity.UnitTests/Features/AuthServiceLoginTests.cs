using Identity.Api.Features.Auth;

using Microsoft.EntityFrameworkCore;

using Shouldly;

namespace Identity.UnitTests.Features;

[TestClass]
public sealed class AuthServiceLoginTests
{
    [TestMethod]
    public async Task Login_ShouldIssueTokens_AndStoreOnlyTheRefreshTokenHash()
    {
        // Arrange
        using TestHost host = new ();
        var user = await host.AddUserAsync();

        // Act
        var session = await host.Auth.LoginAsync(new LoginRequest("jo@shop.test", TestHost.Password), CancellationToken.None);

        // Assert
        session.Response.AccessToken.ShouldNotBeNullOrEmpty();
        session.Response.ExpiresAt.ShouldBe(TestHost.Start.AddMinutes(15));
        session.RefreshTokenExpiresAt.ShouldBe(TestHost.Start.AddDays(14));
        var stored = await host.Db.RefreshTokens.SingleAsync();
        stored.UserId.ShouldBe(user.Id);
        stored.TokenHash.ShouldNotBe(session.RefreshToken);
        stored.TokenHash.Length.ShouldBe(64);
    }

    [TestMethod]
    [DataRow("jo@shop.test", "Wrong123!")]
    [DataRow("nobody@shop.test", TestHost.Password)]
    public async Task Login_ShouldFail_WhenEmailOrPasswordIsWrong(string email, string password)
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync();

        // Act
        var login = () => host.Auth.LoginAsync(new LoginRequest(email, password), CancellationToken.None);

        // Assert
        await login.ShouldThrowAsync<AuthenticationFailedException>();
        (await host.Db.RefreshTokens.CountAsync()).ShouldBe(0);
    }

    [TestMethod]
    public async Task Login_ShouldFail_WhenEmailIsNotConfirmed()
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync(confirmed: false);

        // Act
        var login = () => host.Auth.LoginAsync(new LoginRequest("jo@shop.test", TestHost.Password), CancellationToken.None);

        // Assert
        await login.ShouldThrowAsync<AuthenticationFailedException>();
    }

    [TestMethod]
    public async Task Login_ShouldFail_WithTheRightPassword_AfterFiveWrongOnes()
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync();
        for (var attempt = 0; attempt < 5; attempt++)
        {
            await Should.ThrowAsync<AuthenticationFailedException>(() =>
                host.Auth.LoginAsync(new LoginRequest("jo@shop.test", "Wrong123!"), CancellationToken.None)
            );
        }

        // Act
        var login = () => host.Auth.LoginAsync(new LoginRequest("jo@shop.test", TestHost.Password), CancellationToken.None);

        // Assert
        await login.ShouldThrowAsync<AuthenticationFailedException>();
    }
}
