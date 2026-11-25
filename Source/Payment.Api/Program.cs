using Microsoft.Extensions.Options;

using Payment.Api;
using Payment.Api.Features.Payments;

using Shared.Database;
using Shared.Messaging;

using Stripe;
using Stripe.Checkout;

var builder = WebApplication.CreateBuilder(args);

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

app.Run();
