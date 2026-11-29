using Inventory.Api;
using Inventory.Api.Features.Stock;

using Shared.Configuration;
using Shared.Database;
using Shared.Messaging;
using Shared.Observability;
using Shared.Web;

var builder = WebApplication.CreateBuilder(args);

// Prod reads its secrets from Key Vault (KeyVault:Uri); local development keeps appsettings.Local.json.
builder.Configuration.AddKeyVaultSecrets(builder.Environment.ApplicationName);

// Logs also go to Loki when OpenTelemetry:LogsEndpoint is set (compose.yaml), tagged per order purchase.
builder.AddObservability();

builder.Services.AddDatabase<InventoryDbContext>(builder.Configuration);
builder.Services.AddMessaging<InventoryDbContext>(
    builder.Configuration,
    bus =>
    {
        bus.AddConsumer<ReserveStockConsumer>();
        bus.AddConsumer<ConfirmStockConsumer>();
        bus.AddConsumer<ReleaseStockConsumer>();
    }
);

// The stock pages need an Admin access token from Identity.Api (Authentication:Schemes:Bearer).
builder.Services.AddAccessTokens();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IStockService, StockService>();
builder.Services.AddControllers();
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthEndpoints();

app.Run();
