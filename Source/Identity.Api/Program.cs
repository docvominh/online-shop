using System.Threading.RateLimiting;

using Azure.Communication.Email;

using Identity.Api;
using Identity.Api.Email;
using Identity.Api.Features.Auth;
using Identity.Api.Features.Keys;

using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddUserStore(options => options.UseNpgsql(builder.Configuration.GetConnectionString("Database")));

builder.Services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.Section).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<EmailOptions>().BindConfiguration(EmailOptions.Section).ValidateDataAnnotations().ValidateOnStart();
var signingKey = SigningKey.Load(builder.Configuration, builder.Environment);
builder.Services.AddSingleton(signingKey);

// Only /api/auth/revoke needs a signed-in user; it accepts this service's own access tokens.
var jwt = builder.Configuration.GetSection(JwtOptions.Section).Get<JwtOptions>()!;
builder.Services.AddAuthentication()
    .AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters.ValidIssuer = jwt.Issuer.TrimEnd('/');
            options.TokenValidationParameters.ValidAudience = jwt.Audience;
            options.TokenValidationParameters.IssuerSigningKey = signingKey.ValidationKey;
            options.TokenValidationParameters.NameClaimType = "name";
            options.TokenValidationParameters.RoleClaimType = "roles";
        }
    );
builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy(AuthController.EmailRateLimit, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(15) }
            )
        );
    }
);

if (builder.Configuration.GetConnectionString("AzureCommunicationService") is { Length: > 0 } emailConnection)
{
    builder.Services.AddSingleton(new EmailClient(emailConnection));
    builder.Services.AddSingleton<IEmailSender, AzureEmailSender>();
}
else
{
    builder.Services.AddSingleton<IEmailSender, LogEmailSender>();
}

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<ITokenService, TokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<AuthExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
