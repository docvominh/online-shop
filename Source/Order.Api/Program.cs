using MassTransit;

using Order.Api;
using Order.Api.Features.Emails;
using Order.Api.Features.Manage;
using Order.Api.Features.Orders;
using Order.Api.Features.Products;
using Order.Api.Saga;

using Shared.Database;
using Shared.Messaging;
using Shared.Observability;
using Shared.Web;
using Shared.Web.Email;

var builder = WebApplication.CreateBuilder(args);

// Logs also go to Loki when OpenTelemetry:LogsEndpoint is set (compose.yaml), tagged per order purchase.
builder.AddObservability();

builder.Services.AddDatabase<OrderDbContext>(builder.Configuration);
builder.Services.AddMessaging<OrderDbContext>(
    builder.Configuration,
    bus =>
    {
        bus.AddConsumer<ProductUpdatedConsumer>();
        bus.AddConsumer<OrderStockChangedConsumer>();
        bus.AddConsumer<OrderSubmittedEmailConsumer>();
        bus.AddConsumer<OrderPaidEmailConsumer>();
        bus.AddConsumer<PaidOrderRestoreConsumer>();
        bus.AddConsumer<OrderShippedEmailConsumer>();
        bus.AddSagaStateMachine<OrderStateMachine, OrderState>()
            .EntityFrameworkRepository(repository =>
                {
                    repository.ExistingDbContext<OrderDbContext>();
                    repository.UsePostgres();
                }
            );
    }
);

// Browser origins allowed to call the Api directly, e.g. the Store's dev server (Cors:AllowedOrigins).
builder.Services.AddConfiguredCors(builder.Configuration);

// The admin's order pages need an Admin access token from Identity.Api (Authentication:Schemes:Bearer).
builder.Services.AddAccessTokens();

// Order emails link to the Store (Email:ClientUrl) and copy the shop (OrderEmail); like Identity.Api's, they are only logged.
builder.Services.AddOptions<EmailOptions>().BindConfiguration(EmailOptions.Section).ValidateDataAnnotations().ValidateOnStart();
builder.Services.AddOptions<OrderEmailOptions>().BindConfiguration(OrderEmailOptions.Section);
builder.Services.AddSingleton<IEmailSender, LogEmailSender>();
builder.Services.AddScoped<OrderEmails>();

builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<IOrderService, OrderService>();
builder.Services.AddScoped<IManagerOrderService, ManagerOrderService>();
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
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();
