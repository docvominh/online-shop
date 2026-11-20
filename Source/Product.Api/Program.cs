using System.Text.Json.Serialization;

using Product.Api;
using Product.Api.Features.Catalog;
using Product.Api.Features.Manage;

using Shared.Messaging;

var builder = WebApplication.CreateBuilder(args);

// Product only publishes (ProductUpdated); it has no consumers yet.
builder.Services.AddMessaging<ProductDbContext>(builder.Configuration, _ => { });

// Access tokens from Microsoft Entra External ID. Authority and audience are read from
// Authentication:Schemes:Bearer; until they are set, every admin call answers 401.
builder.Services.AddAuthentication()
    .AddJwtBearer(options =>
        {
            options.MapInboundClaims = false;
            options.TokenValidationParameters.NameClaimType = "name";
            options.TokenValidationParameters.RoleClaimType = "roles";
        }
    );
builder.Services.AddAuthorization();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<ICatalogService, CatalogService>();
builder.Services.AddScoped<IProductAdminService, ProductAdminService>();
builder.Services.AddScoped<ITagAdminService, TagAdminService>();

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
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
