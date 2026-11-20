using System.ComponentModel.DataAnnotations;

namespace Identity.Api.Features.Auth;

public sealed record LoginRequest([Required, EmailAddress] string Email, [Required] string Password);

// Property records, not positional ones: MVC only runs [Compare] on properties, and rejects property attributes on a
// positional record.
public sealed record RegisterRequest
{
    [Required, EmailAddress, MaxLength(256)] public required string Email { get; init; }

    [Required, MaxLength(256)] public required string FirstName { get; init; }

    [MaxLength(256)] public string? LastName { get; init; }

    [Required, StringLength(100, MinimumLength = 6, ErrorMessage = PasswordLength)]
    public required string Password { get; init; }

    [Compare(nameof(Password), ErrorMessage = PasswordsDiffer)] public string? ConfirmPassword { get; init; }

    internal const string PasswordLength = "The {0} must be at least {2} and at max {1} characters long.";
    internal const string PasswordsDiffer = "The password and confirmation password do not match.";
}

public sealed record ConfirmEmailRequest([Required] string UserId, [Required] string Code);

public sealed record ForgotPasswordRequest([Required, EmailAddress] string Email);

public sealed record ResetPasswordRequest
{
    [Required, EmailAddress] public required string Email { get; init; }

    [Required] public required string Code { get; init; }

    [Required, StringLength(100, MinimumLength = 6, ErrorMessage = RegisterRequest.PasswordLength)]
    public required string Password { get; init; }

    [Compare(nameof(Password), ErrorMessage = RegisterRequest.PasswordsDiffer)] public string? ConfirmPassword { get; init; }
}

// The body of login and refresh. The refresh token never goes in a body: it travels in an HttpOnly cookie.
public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt);

public sealed record AuthSession(AuthResponse Response, string RefreshToken, DateTimeOffset RefreshTokenExpiresAt);

// Wrong email or password, unconfirmed or locked out account, or an unusable refresh token: always a plain 401, so the
// response doesn't tell which.
public sealed class AuthenticationFailedException() : Exception("Authentication failed.");

// 400 with a ValidationProblemDetails body, keyed like model validation errors.
public sealed class ValidationException(IReadOnlyDictionary<string, string[]> errors) : Exception("Validation failed.")
{
    public ValidationException(string field, string message) : this(new Dictionary<string, string[]> { [field] = [message] })
    {
    }

    public IReadOnlyDictionary<string, string[]> Errors { get; } = errors;
}
