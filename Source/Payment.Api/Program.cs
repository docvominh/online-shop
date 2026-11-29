using Microsoft.Extensions.Options;

using Payment.Api;
using Payment.Api.Features.Payments;

using Shared.Configuration;
using Shared.Database;
using Shared.Messaging;
using Shared.Observability;

using Stripe;
using Stripe.Checkout;

var builder = WebApplication.CreateBuilder(args);

// Prod reads its secrets from Key Vault (KeyVault:Uri); local development keeps appsettings.Local.json.
builder.Configuration.AddKeyVaultSecrets(builder.Environment.ApplicationName);

// Logs also go to Loki when OpenTelemetry:LogsEndpoint is set (compose.yaml), tagged per order purchase.
builder.AddObservability();

builder.Services.AddDatabase<PaymentDbContext>(builder.Configuration);
builder.Services.AddMessaging<PaymentDbContext>(
    builder.Configuration,
    bus =>
    {
        bus.AddConsumer<CreatePaymentSessionConsumer>();
        bus.AddConsumer<CancelPaymentSessionConsumer>();
    }
);

builder.Services.AddOptions<StripeOptions>()
    .Bind(builder.Configuration.GetSection(StripeOptions.Section))
    .ValidateOnStart();
// One thread-safe client with its own key, instead of the global StripeConfiguration.ApiKey.
builder.Services.AddSingleton(provider =>
    new SessionService(new StripeClient(provider.GetRequiredService<IOptions<StripeOptions>>().Value.SecretKey))
);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IPaymentService, PaymentService>();

builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.MapControllers();
app.MapHealthEndpoints();

app.Run();
