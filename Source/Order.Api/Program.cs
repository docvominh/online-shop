using MassTransit;

using Order.Api;
using Order.Api.Features.Orders;
using Order.Api.Features.Products;
using Order.Api.Saga;

using Shared.Messaging;
using Shared.Web;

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

// Browser origins allowed to call the Api directly, e.g. the Store's dev server (Cors:AllowedOrigins).
builder.Services.AddConfiguredCors(builder.Configuration);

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
app.UseCors();
app.MapControllers();

app.Run();
