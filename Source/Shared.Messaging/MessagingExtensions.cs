using MassTransit;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Messaging;

public static class MessagingExtensions
{
    private const string HealthCheckName = "messaging";

    // Registers the message broker with a transactional outbox in TDbContext (register it first, e.g. with AddDatabase),
    // so a database change and the messages it causes are saved together and nothing is lost or sent twice if the
    // service crashes in between.
    //   ConnectionStrings:ServiceBus  Azure Service Bus (Standard tier or higher: topics are needed); used when set
    //   ConnectionStrings:RabbitMq    amqp://user:password@host:5672; used otherwise (local development)
    public static IServiceCollection AddMessaging<TDbContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator> configure)
        where TDbContext : DbContext
    {
        services.AddMassTransit(bus =>
            {
                bus.SetKebabCaseEndpointNameFormatter();

                // MassTransit's own health check (/health/ready): Unhealthy while the bus can't reach the broker.
                bus.ConfigureHealthCheckOptions(health => health.Name = HealthCheckName);

                // Messages published outside a consumer (e.g. from a controller) are written to the outbox on SaveChanges.
                bus.AddEntityFrameworkOutbox<TDbContext>(outbox =>
                    {
                        outbox.UsePostgres();
                        outbox.UseBusOutbox();
                    }
                );

                // Consumers run in one transaction with their outgoing messages; the inbox drops redelivered messages.
                // Retry comes first so a concurrency conflict re-runs the whole consumer with fresh data.
                bus.AddConfigureEndpointsCallback((context, _, endpoint) =>
                    {
                        endpoint.UseMessageRetry(retry => retry.Intervals(100, 500, 1000, 5000));
                        endpoint.UseEntityFrameworkOutbox<TDbContext>(context);
                    }
                );

                configure(bus);

                if (configuration.GetConnectionString("ServiceBus") is { Length: > 0 } serviceBus)
                {
                    bus.UsingAzureServiceBus((context, azure) =>
                        {
                            azure.Host(serviceBus);
                            UseOrderCorrelation(azure, context);
                            azure.ConfigureEndpoints(context);
                        }
                    );
                }
                else
                {
                    bus.UsingRabbitMq((context, rabbit) =>
                        {
                            var connectionString = configuration.GetConnectionString("RabbitMQ")
                                                   ?? throw new InvalidOperationException(
                                                       "Set ConnectionStrings:ServiceBus (Azure) or ConnectionStrings:RabbitMq.");
                            rabbit.Host(new Uri(connectionString));
                            UseOrderCorrelation(rabbit, context);
                            rabbit.ConfigureEndpoints(context);
                        }
                    );
                }
            }
        );

        return services;
    }

    // Every message about an order carries its id as CorrelationId, and logs written while one is consumed are tagged
    // with it (OrderCorrelationFilters).
    public static void UseOrderCorrelation(IBusFactoryConfigurator bus, IRegistrationContext context)
    {
        bus.UseConsumeFilter(typeof(OrderCorrelationConsumeFilter<>), context);
        bus.UsePublishFilter(typeof(OrderCorrelationPublishFilter<>), context);
        bus.UseSendFilter(typeof(OrderCorrelationPublishFilter<>), context);
    }
}
