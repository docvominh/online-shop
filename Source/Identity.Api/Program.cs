using System.Threading.RateLimiting;


using Identity.Api;
using Identity.Api.Features.Auth;
using Identity.Api.Features.Keys;

using Shared.Configuration;
using Shared.Database;
using Shared.Observability;
using Shared.Web.Email;

var builder = WebApplication.CreateBuilder(args);

// Prod reads its secrets from Key Vault (KeyVault:Uri); local development keeps appsettings.Local.json.
builder.Configuration.AddKeyVaultSecrets(builder.Environment.ApplicationName);

// Logs also go to Loki when OpenTelemetry:LogsEndpoint is set (compose.yaml), tagged per order purchase.
builder.AddObservability();

builder.Services.AddDatabase<UserDbContext>(builder.Configuration);
builder.Services.AddUserStore();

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

builder.Services.AddSingleton<IEmailSender, LogEmailSender>();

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
app.MapHealthEndpoints();

app.Run();
