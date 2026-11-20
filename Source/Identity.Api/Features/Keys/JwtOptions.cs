using System.ComponentModel.DataAnnotations;

namespace Identity.Api.Features.Keys;

public sealed class JwtOptions
{
    public const string Section = "Jwt";

    // This service's public URL; other services set it as their Authority and find the keys under it.
    [Required] public string Issuer { get; init; } = "";

    [Required] public string Audience { get; init; } = "";

    [Range(1, 60)] public int AccessTokenMinutes { get; init; } = 15;

    [Range(1, 90)] public int RefreshTokenDays { get; init; } = 14;
}
