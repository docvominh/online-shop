using MassTransit;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Messaging;

public static class MessagingExtensions
{
    // Registers the service's database and RabbitMQ with a transactional outbox, so a database change and the messages it
    // causes are saved together and nothing is lost or sent twice if the service crashes in between.
    //   ConnectionStrings:Database  SQL Server database of this service
    //   ConnectionStrings:RabbitMq  amqp://user:password@host:5672
    public static IServiceCollection AddMessaging<TDbContext>(
        this IServiceCollection services,
        IConfiguration configuration,
        Action<IBusRegistrationConfigurator> configure
    ) where TDbContext : DbContext
    {
        services.AddDbContext<TDbContext>(options => options.UseSqlServer(configuration.GetConnectionString("Database")));

        services.AddMassTransit(bus =>
            {
                bus.SetKebabCaseEndpointNameFormatter();

                // Messages published outside a consumer (e.g. from a controller) are written to the outbox on SaveChanges.
                bus.AddEntityFrameworkOutbox<TDbContext>(outbox =>
                    {
                        outbox.UseSqlServer();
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

                bus.UsingRabbitMq((context, rabbit) =>
                    {
                        rabbit.Host(new Uri(configuration.GetConnectionString("RabbitMq")
                                            ?? throw new InvalidOperationException("ConnectionStrings:RabbitMq is not configured.")));
                        rabbit.ConfigureEndpoints(context);
                    }
                );
            }
        );

        return services;
    }
}
