using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

using Identity.Api.Domain;
using Identity.Api.Email;
using Identity.Api.Features.Keys;

using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Identity.Api.Features.Auth;

public interface IAuthService
{
    Task<AuthSession> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<AuthSession> RefreshAsync(string? refreshToken, CancellationToken cancellationToken);

    Task RevokeAsync(string userId, string? refreshToken, CancellationToken cancellationToken);

    Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);

    Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken);

    Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken);

    Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken);
}

public sealed class AuthService(
    UserManager<AppUser> users,
    SignInManager<AppUser> signIn,
    UserDbContext db,
    ITokenService tokens,
    IEmailSender email,
    IOptions<JwtOptions> jwtOptions,
    IOptions<EmailOptions> emailOptions,
    TimeProvider time
) : IAuthService
{
    public async Task<AuthSession> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(request.Email);

        // Also enforces lockout and RequireConfirmedAccount.
        if (user is null || !(await signIn.CheckPasswordSignInAsync(user, request.Password, lockoutOnFailure: true)).Succeeded)
        {
            throw new AuthenticationFailedException();
        }

        var (session, refreshToken) = await CreateSessionAsync(user);
        db.RefreshTokens.Add(refreshToken);
        await db.SaveChangesAsync(cancellationToken);

        return session;
    }

    public async Task<AuthSession> RefreshAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        var current = await FindActiveAsync(refreshToken, cancellationToken) ?? throw new AuthenticationFailedException();
        var user = await users.FindByIdAsync(current.UserId);

        if (user is null || !await signIn.CanSignInAsync(user) || await users.IsLockedOutAsync(user))
        {
            throw new AuthenticationFailedException();
        }

        var (session, next) = await CreateSessionAsync(user);
        current.Revoke(time.GetUtcNow(), next.TokenHash);
        db.RefreshTokens.Add(next);

        try
        {
            // The revocation and the new token are saved together.
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Another refresh with the same token won the race.
            throw new AuthenticationFailedException();
        }

        return session;
    }

    public async Task RevokeAsync(string userId, string? refreshToken, CancellationToken cancellationToken)
    {
        var current = await FindActiveAsync(refreshToken, cancellationToken);

        if (current is null || current.UserId != userId)
        {
            return;
        }

        current.Revoke(time.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        AppUser user = new (request.Email, request.FirstName, request.LastName, time.GetUtcNow());
        EnsureSucceeded(await users.CreateAsync(user, request.Password));

        var code = Encode(await users.GenerateEmailConfirmationTokenAsync(user));
        await SendLinkAsync(
            request.Email,
            "Confirm your email",
            "Please confirm your account by",
            $"/confirm-email?userId={Uri.EscapeDataString(user.Id)}&code={Uri.EscapeDataString(code)}",
            cancellationToken
        );
    }

    public async Task ConfirmEmailAsync(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(request.UserId) ?? throw InvalidCode();

        EnsureSucceeded(await users.ConfirmEmailAsync(user, Decode(request.Code)));
    }

    public async Task ForgotPasswordAsync(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(request.Email);

        // Don't reveal that the user does not exist or is not confirmed.
        if (user is null || !await users.IsEmailConfirmedAsync(user))
        {
            return;
        }

        var code = Encode(await users.GeneratePasswordResetTokenAsync(user));
        await SendLinkAsync(
            request.Email,
            "Reset Password",
            "Please reset your password by",
            $"/reset-password?email={Uri.EscapeDataString(request.Email)}&code={Uri.EscapeDataString(code)}",
            cancellationToken
        );
    }

    public async Task ResetPasswordAsync(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(request.Email);

        // Don't reveal that the user does not exist.
        if (user is null)
        {
            return;
        }

        EnsureSucceeded(await users.ResetPasswordAsync(user, Decode(request.Code), request.Password));
    }

    private async Task<(AuthSession Session, RefreshToken RefreshToken)> CreateSessionAsync(AppUser user)
    {
        var (accessToken, expiresAt) = tokens.CreateAccessToken(user, await users.GetRolesAsync(user));
        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64));
        RefreshToken refreshToken = new (Guid.CreateVersion7(), user.Id, Hash(raw), time.GetUtcNow().AddDays(jwtOptions.Value.RefreshTokenDays));

        return (new AuthSession(new AuthResponse(accessToken, expiresAt), raw, refreshToken.ExpiresAt), refreshToken);
    }

    private async Task<RefreshToken?> FindActiveAsync(string? refreshToken, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(refreshToken))
        {
            return null;
        }

        var hash = Hash(refreshToken);
        var token = await db.RefreshTokens.SingleOrDefaultAsync(x => x.TokenHash == hash, cancellationToken);

        return token is not null && token.IsActive(time.GetUtcNow()) ? token : null;
    }

    private Task SendLinkAsync(string to, string subject, string text, string path, CancellationToken cancellationToken)
    {
        var link = HtmlEncoder.Default.Encode(emailOptions.Value.ClientUrl.TrimEnd('/') + path);

        return email.SendAsync(to, subject, $"{text} <a href='{link}'>clicking here</a>.", cancellationToken);
    }

    private static string Hash(string refreshToken) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken)));

    // Identity's tokens contain characters that are not URL safe, so they travel base64url encoded.
    private static string Encode(string code) => WebEncoders.Base64UrlEncode(Encoding.UTF8.GetBytes(code));

    private static string Decode(string code)
    {
        try
        {
            return Encoding.UTF8.GetString(WebEncoders.Base64UrlDecode(code));
        }
        catch (FormatException)
        {
            throw InvalidCode();
        }
    }

    private static ValidationException InvalidCode() => new ("Code", "The link is invalid or has expired.");

    private static void EnsureSucceeded(IdentityResult result)
    {
        if (!result.Succeeded)
        {
            throw new ValidationException(
                result.Errors
                    .GroupBy(error => error.Code)
                    .ToDictionary(group => group.Key, group => group.Select(error => error.Description).ToArray())
            );
        }
    }
}
