using MassTransit;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Shared.Messaging;

using Shouldly;

namespace Shared.UnitTests.Messaging;

[TestClass]
public sealed class MessagingExtensionsTests
{
    private const string Database = "Host=localhost;Database=test";
    private const string RabbitMq = "amqp://guest:guest@localhost:5672";
    private const string ServiceBus = "Endpoint=sb://shop-test.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=a2V5";

    [TestMethod]
    public async Task AddMessaging_ShouldUseRabbitMq_WhenServiceBusIsNotSet()
    {
        // Arrange
        var configuration = Configuration(("ConnectionStrings:RabbitMq", RabbitMq));

        // Act
        var address = await BusAddressAsync(configuration);

        // Assert
        address.Scheme.ShouldBe("rabbitmq");
        address.Host.ShouldBe("localhost");
    }

    [TestMethod]
    public async Task AddMessaging_ShouldUseServiceBus_WhenSet_EvenWithRabbitMq()
    {
        // Arrange
        var configuration = Configuration(("ConnectionStrings:ServiceBus", ServiceBus), ("ConnectionStrings:RabbitMq", RabbitMq));

        // Act
        var address = await BusAddressAsync(configuration);

        // Assert
        address.Scheme.ShouldBe("sb");
        address.Host.ShouldBe("shop-test.servicebus.windows.net");
    }

    [TestMethod]
    public async Task AddMessaging_ShouldFail_WithoutABroker()
    {
        // Arrange
        var configuration = Configuration();

        // Act
        var resolve = () => BusAddressAsync(configuration);

        // Assert
        (await resolve.ShouldThrowAsync<Exception>()).ToString().ShouldContain("ConnectionStrings:ServiceBus");
    }

    // Building the bus reads the transport settings but does not connect to the broker or the database.
    private static async Task<Uri> BusAddressAsync(IConfiguration configuration)
    {
        await using var provider = new ServiceCollection()
            .AddLogging()
            .AddMessaging<TestDbContext>(configuration, _ => { })
            .BuildServiceProvider();

        return provider.GetRequiredService<IBusControl>().Address;
    }

    private static IConfiguration Configuration(params (string Key, string Value)[] values) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(values.Select(v => KeyValuePair.Create(v.Key, (string?)v.Value)).Append(KeyValuePair.Create("ConnectionStrings:Database", (string?)Database)))
            .Build();

    private sealed class TestDbContext(DbContextOptions<TestDbContext> options) : DbContext(options);
}
