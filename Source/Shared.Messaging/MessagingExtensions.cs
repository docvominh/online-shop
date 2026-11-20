using MassTransit;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Messaging;

public static class MessagingExtensions
{
    // Registers the service's database and message broker with a transactional outbox, so a database change and the
    // messages it causes are saved together and nothing is lost or sent twice if the service crashes in between.
    //   ConnectionStrings:Database    PostgreSQL database of this service
    //   ConnectionStrings:ServiceBus  Azure Service Bus (Standard tier or higher: topics are needed); used when set
    //   ConnectionStrings:RabbitMq    amqp://user:password@host:5672; used otherwise (local development)
    public static IServiceCollection AddMessaging<TDbContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator> configure
    ) where TDbContext : DbContext
    {
        services.AddDbContext<TDbContext>(options => options.UseNpgsql(configuration.GetConnectionString("Database")));

        services.AddMassTransit(bus =>
            {
                bus.SetKebabCaseEndpointNameFormatter();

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
                            azure.ConfigureEndpoints(context);
                        }
                    );
                }
                else
                {
                    bus.UsingRabbitMq((context, rabbit) =>
                        {
                            rabbit.Host(new Uri(configuration.GetConnectionString("RabbitMq")
                                                ?? throw new InvalidOperationException(
                                                    "Set ConnectionStrings:ServiceBus (Azure) or ConnectionStrings:RabbitMq.")));
                            rabbit.ConfigureEndpoints(context);
                        }
                    );
                }
            }
        );

        return services;
    }
}
