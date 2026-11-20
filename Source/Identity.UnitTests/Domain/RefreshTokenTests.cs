using Identity.Api.Domain;

using Shouldly;

namespace Identity.UnitTests.Domain;

[TestClass]
public sealed class RefreshTokenTests
{
    private static readonly DateTimeOffset Now = TestHost.Start;

    [TestMethod]
    public void IsActive_ShouldBeTrue_UntilItExpires()
    {
        // Arrange
        RefreshToken token = new (Guid.NewGuid(), "user", "HASH", Now.AddDays(1));

        // Act
        var (before, atExpiry) = (token.IsActive(Now), token.IsActive(Now.AddDays(1)));

        // Assert
        before.ShouldBeTrue();
        atExpiry.ShouldBeFalse();
    }

    [TestMethod]
    public void Revoke_ShouldDeactivate_AndKeepTheFirstRevocation()
    {
        // Arrange
        RefreshToken token = new (Guid.NewGuid(), "user", "HASH", Now.AddDays(1));

        // Act
        token.Revoke(Now, "NEXT");
        token.Revoke(Now.AddHours(1), "LATER");

        // Assert
        token.IsActive(Now).ShouldBeFalse();
        token.RevokedAt.ShouldBe(Now);
        token.ReplacedByTokenHash.ShouldBe("NEXT");
    }
}
