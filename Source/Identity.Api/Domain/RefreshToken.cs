namespace Identity.Api.Domain;

// One sign-in session. The client holds the raw token in an HttpOnly cookie; only its SHA-256 hash is stored.
// Each refresh revokes the token and issues a new one (rotation), so a stolen token works at most once.
public sealed class RefreshToken
{
    public RefreshToken(Guid id, string userId, string tokenHash, DateTimeOffset expiresAt)
    {
        Id = id;
        UserId = userId;
        TokenHash = tokenHash;
        ExpiresAt = expiresAt;
    }

    public Guid Id { get; private init; }

    public string UserId { get; private init; }

    public string TokenHash { get; private init; }

    public DateTimeOffset ExpiresAt { get; private init; }

    // Also the concurrency token: two refreshes racing with the same token can't both succeed.
    public DateTimeOffset? RevokedAt { get; private set; }

    public string? ReplacedByTokenHash { get; private set; }

    public bool IsActive(DateTimeOffset now) => RevokedAt is null && ExpiresAt > now;

    public void Revoke(DateTimeOffset now, string? replacedByTokenHash = null)
    {
        if (RevokedAt is not null)
        {
            return;
        }

        RevokedAt = now;
        ReplacedByTokenHash = replacedByTokenHash;
    }
}
