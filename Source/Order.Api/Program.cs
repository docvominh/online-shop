using MassTransit;

using Order.Api;
using Order.Api.Features.Orders;
using Order.Api.Features.Products;
using Order.Api.Saga;

using Shared.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMessaging<OrderDbContext>(
    builder.Configuration,
    bus =>
    {
        bus.AddConsumer<ProductUpdatedConsumer>();
        bus.AddSagaStateMachine<OrderStateMachine, OrderState>()
            .EntityFrameworkRepository(repository =>
                {
                    repository.ExistingDbContext<OrderDbContext>();
                    repository.UseSqlServer();
                }
            );
    }
);

builder.Services.AddScoped<IOrderService, OrderService>();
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
