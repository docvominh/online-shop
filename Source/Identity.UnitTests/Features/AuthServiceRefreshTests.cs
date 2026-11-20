using Identity.Api.Features.Auth;

using Microsoft.EntityFrameworkCore;

using Shouldly;

namespace Identity.UnitTests.Features;

[TestClass]
public sealed class AuthServiceRefreshTests
{
    [TestMethod]
    public async Task Refresh_ShouldIssueNewTokens_AndRevokeTheUsedOne()
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync();
        var login = await host.Auth.LoginAsync(new LoginRequest("jo@shop.test", TestHost.Password), CancellationToken.None);
        host.Time.Advance(TimeSpan.FromMinutes(20));

        // Act
        var refreshed = await host.Auth.RefreshAsync(login.RefreshToken, CancellationToken.None);

        // Assert
        refreshed.RefreshToken.ShouldNotBe(login.RefreshToken);
        refreshed.Response.ExpiresAt.ShouldBe(TestHost.Start.AddMinutes(35));
        var tokens = await host.Db.RefreshTokens.ToListAsync();
        tokens.Count.ShouldBe(2);
        var used = tokens.Single(token => token.RevokedAt is not null);
        used.ReplacedByTokenHash.ShouldBe(tokens.Single(token => token.RevokedAt is null).TokenHash);
    }

    [TestMethod]
    public async Task Refresh_ShouldFail_WhenTheTokenWasAlreadyUsed()
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync();
        var login = await host.Auth.LoginAsync(new LoginRequest("jo@shop.test", TestHost.Password), CancellationToken.None);
        await host.Auth.RefreshAsync(login.RefreshToken, CancellationToken.None);

        // Act
        var reuse = () => host.Auth.RefreshAsync(login.RefreshToken, CancellationToken.None);

        // Assert
        await reuse.ShouldThrowAsync<AuthenticationFailedException>();
    }

    [TestMethod]
    public async Task Refresh_ShouldFail_WhenTheTokenHasExpired()
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync();
        var login = await host.Auth.LoginAsync(new LoginRequest("jo@shop.test", TestHost.Password), CancellationToken.None);
        host.Time.Advance(TimeSpan.FromDays(14));

        // Act
        var refresh = () => host.Auth.RefreshAsync(login.RefreshToken, CancellationToken.None);

        // Assert
        await refresh.ShouldThrowAsync<AuthenticationFailedException>();
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    [DataRow("not-a-token")]
    public async Task Refresh_ShouldFail_WhenTheCookieIsMissingOrUnknown(string? refreshToken)
    {
        // Arrange
        using TestHost host = new ();

        // Act
        var refresh = () => host.Auth.RefreshAsync(refreshToken, CancellationToken.None);

        // Assert
        await refresh.ShouldThrowAsync<AuthenticationFailedException>();
    }

    [TestMethod]
    public async Task RevokingTheSameTokenTwice_ShouldFailTheSecondSave_SoRacingRefreshesCantBothWin()
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync();
        await host.Auth.LoginAsync(new LoginRequest("jo@shop.test", TestHost.Password), CancellationToken.None);
        var (firstDb, secondDb) = (host.Db, host.Db);
        var (first, second) = (await firstDb.RefreshTokens.SingleAsync(), await secondDb.RefreshTokens.SingleAsync());
        first.Revoke(TestHost.Start, "AAAA");
        await firstDb.SaveChangesAsync();
        second.Revoke(TestHost.Start, "BBBB");

        // Act
        var save = () => secondDb.SaveChangesAsync();

        // Assert
        await save.ShouldThrowAsync<DbUpdateConcurrencyException>();
    }

    [TestMethod]
    public async Task Revoke_ShouldEndTheSession()
    {
        // Arrange
        using TestHost host = new ();
        var user = await host.AddUserAsync();
        var login = await host.Auth.LoginAsync(new LoginRequest("jo@shop.test", TestHost.Password), CancellationToken.None);

        // Act
        await host.Auth.RevokeAsync(user.Id, login.RefreshToken, CancellationToken.None);

        // Assert
        await Should.ThrowAsync<AuthenticationFailedException>(() => host.Auth.RefreshAsync(login.RefreshToken, CancellationToken.None));
    }

    [TestMethod]
    public async Task Revoke_ShouldIgnoreAnotherUsersToken()
    {
        // Arrange
        using TestHost host = new ();
        await host.AddUserAsync();
        var other = await host.AddUserAsync("other@shop.test");
        var login = await host.Auth.LoginAsync(new LoginRequest("jo@shop.test", TestHost.Password), CancellationToken.None);

        // Act
        await host.Auth.RevokeAsync(other.Id, login.RefreshToken, CancellationToken.None);

        // Assert
        (await host.Auth.RefreshAsync(login.RefreshToken, CancellationToken.None)).RefreshToken.ShouldNotBeNullOrEmpty();
    }
}
