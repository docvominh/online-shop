using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.JsonWebTokens;

namespace Identity.Api.Features.Auth;

[ApiController]
[Route("api/auth")]
[Produces("application/json")]
public sealed class AuthController(IAuthService auth) : ControllerBase
{
    public const string RefreshTokenCookie = "refresh_token";

    // Register and forgot-password send emails, so they are limited per client IP.
    public const string EmailRateLimit = "auth-email";

    [HttpPost("login")]
    public async Task<AuthResponse> Login(LoginRequest request, CancellationToken cancellationToken) =>
        WriteSession(await auth.LoginAsync(request, cancellationToken));

    [HttpPost("refresh")]
    public async Task<AuthResponse> Refresh(CancellationToken cancellationToken) =>
        WriteSession(await auth.RefreshAsync(Request.Cookies[RefreshTokenCookie], cancellationToken));

    [HttpPost("revoke")]
    [Authorize]
    public async Task<IActionResult> Revoke(CancellationToken cancellationToken)
    {
        await auth.RevokeAsync(User.FindFirst(JwtRegisteredClaimNames.Sub)!.Value, Request.Cookies[RefreshTokenCookie], cancellationToken);
        Response.Cookies.Delete(RefreshTokenCookie, CookieOptions());

        return NoContent();
    }

    [HttpPost("register")]
    [EnableRateLimiting(EmailRateLimit)]
    public async Task<IActionResult> Register(RegisterRequest request, CancellationToken cancellationToken)
    {
        await auth.RegisterAsync(request, cancellationToken);

        return NoContent();
    }

    [HttpPost("confirm-email")]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailRequest request, CancellationToken cancellationToken)
    {
        await auth.ConfirmEmailAsync(request, cancellationToken);

        return NoContent();
    }

    [HttpPost("forgot-password")]
    [EnableRateLimiting(EmailRateLimit)]
    public async Task<IActionResult> ForgotPassword(ForgotPasswordRequest request, CancellationToken cancellationToken)
    {
        await auth.ForgotPasswordAsync(request, cancellationToken);

        return NoContent();
    }

    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(ResetPasswordRequest request, CancellationToken cancellationToken)
    {
        await auth.ResetPasswordAsync(request, cancellationToken);

        return NoContent();
    }

    private AuthResponse WriteSession(AuthSession session)
    {
        var options = CookieOptions();
        options.Expires = session.RefreshTokenExpiresAt;
        Response.Cookies.Append(RefreshTokenCookie, session.RefreshToken, options);

        return session.Response;
    }

    // Only sent back to /api/auth, and never readable by JavaScript.
    private static CookieOptions CookieOptions() => new ()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/api/auth"
    };
}
