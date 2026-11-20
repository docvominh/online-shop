using Inventory.Api;
using Inventory.Api.Features.Stock;

using Shared.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMessaging<InventoryDbContext>(
    builder.Configuration,
    bus =>
    {
        bus.AddConsumer<ReserveStockConsumer>();
        bus.AddConsumer<ConfirmStockConsumer>();
        bus.AddConsumer<ReleaseStockConsumer>();
    }
);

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
app.MapControllers();

app.Run();
