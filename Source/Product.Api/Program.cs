using System.Text.Json.Serialization;

using Azure.Storage.Blobs;

using Product.Api;
using Product.Api.Features.Catalog;
using Product.Api.Features.Files;
using Product.Api.Features.Manage;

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

builder.Services.AddDatabase<ProductDbContext>(builder.Configuration);
// Product publishes ProductUpdated and keeps a copy of Inventory's stock for the store (StockChanged).
builder.Services.AddMessaging<ProductDbContext>(builder.Configuration, bus => bus.AddConsumer<CatalogStockChangedConsumer>());

// Admin calls need an Admin access token from Identity.Api (Authentication:Schemes:Bearer).
builder.Services.AddAccessTokens();

// Browser origins allowed to call the Api directly, e.g. the Store's dev server (Cors:AllowedOrigins).
builder.Services.AddConfiguredCors(builder.Configuration);

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<ILaptopCatalogService, LaptopCatalogService>();
builder.Services.AddScoped<IProductAdminService, ProductAdminService>();
builder.Services.AddScoped<ITagAdminService, TagAdminService>();

// Product images in Blob storage (ConnectionStrings:BlobStorage; azurite locally), served from Storage:PublicUrl.
builder.Services.AddSingleton(_ => new BlobServiceClient(builder.Configuration.GetConnectionString("BlobStorage")));
builder.Services.AddSingleton<IFileStorage, BlobFileStorage>();
builder.Services.AddHealthChecks().AddCheck<BlobStorageHealthCheck>(BlobStorageHealthCheck.Name);
builder.Services.Configure<StorageOptions>(builder.Configuration.GetSection(StorageOptions.Section));
builder.Services.AddScoped<IFileService, FileService>();

builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ValidationExceptionHandler>();
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseExceptionHandler();
app.UseHttpsRedirection();
app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthEndpoints();

app.Run();
