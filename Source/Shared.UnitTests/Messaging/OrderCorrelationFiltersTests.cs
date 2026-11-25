using MassTransit;
using MassTransit.Testing;

using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Shared.Contracts;
using Shared.Messaging;
using Shared.Observability;
using Shared.UnitTests.Logging;

using Shouldly;

namespace Shared.UnitTests.Messaging;

[TestClass]
public sealed class OrderCorrelationFiltersTests
{
    private readonly Guid orderId = Guid.NewGuid();
    private readonly CapturingLoggerProvider logs = new ();
    private ServiceProvider provider = null!;
    private ITestHarness harness = null!;

    [TestInitialize]
    public async Task StartAsync()
    {
        provider = new ServiceCollection()
            .AddLogging(logging => logging.AddProvider(logs))
            .AddMassTransitTestHarness(bus =>
                {
                    bus.AddConsumer<OrderConsumer>();
                    bus.AddConsumer<StockConsumer>();
                    bus.AddConsumer<FailingConsumer>();
                    bus.AddConsumer<FaultConsumer>();
                    bus.UsingInMemory((context, memory) =>
                        {
                            MessagingExtensions.UseOrderCorrelation(memory, context);
                            memory.ConfigureEndpoints(context);
                        }
                    );
                }
            )
            .BuildServiceProvider(true);

        harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
    }

    [TestCleanup]
    public async Task StopAsync()
    {
        await harness.Stop();
        await provider.DisposeAsync();
    }

    [TestMethod]
    public async Task Consume_ShouldTagTheLogs_WithTheOrdersId()
    {
        // Arrange
        var message = new PayByCard(orderId);

        // Act
        await harness.Bus.Publish(message);

        // Assert
        (await harness.GetConsumerHarness<OrderConsumer>().Consumed.Any<PayByCard>()).ShouldBeTrue();
        logs.ScopeOf("handled order", CorrelationLogging.Key).ShouldBe(orderId.ToString());
    }

    [TestMethod]
    public async Task Consume_ShouldNotTag_AMessageThatIsNotAboutAnOrder()
    {
        // Arrange
        var message = new StockChanged(Guid.NewGuid(), 5, DateTimeOffset.UtcNow);

        // Act
        await harness.Bus.Publish(message);

        // Assert
        (await harness.GetConsumerHarness<StockConsumer>().Consumed.Any<StockChanged>()).ShouldBeTrue();
        logs.Lines.ShouldContain(line => line.Message.Contains("handled stock"));
        logs.ScopeOf("handled stock", CorrelationLogging.Key).ShouldBeNull();
    }

    [TestMethod]
    public async Task Publish_ShouldSetTheCorrelationIdHeader_ToTheOrdersId()
    {
        // Arrange
        var message = new PayByCard(orderId);

        // Act
        await harness.Bus.Publish(message);

        // Assert
        var published = await harness.Published.SelectAsync<PayByCard>().First();
        published.Context.CorrelationId.ShouldBe(orderId);
    }

    [TestMethod]
    public async Task Publish_ShouldLeaveTheHeaderAlone_ForAMessageNotAboutAnOrder()
    {
        // Arrange
        var message = new StockChanged(Guid.NewGuid(), 5, DateTimeOffset.UtcNow);

        // Act
        await harness.Bus.Publish(message);

        // Assert
        var published = await harness.Published.SelectAsync<StockChanged>().First();
        published.Context.CorrelationId.ShouldBeNull();
    }

    [TestMethod]
    public async Task ConsumeFault_ShouldTagTheLogs_FromTheOriginalsCorrelationId()
    {
        // Arrange
        var message = new CreatePaymentSession(orderId, "a@shop.test", 10m);

        // Act
        await harness.Bus.Publish(message);

        // Assert
        (await harness.GetConsumerHarness<FaultConsumer>().Consumed.Any<Fault<CreatePaymentSession>>()).ShouldBeTrue();
        logs.ScopeOf("handled fault", CorrelationLogging.Key).ShouldBe(orderId.ToString());
    }

    private sealed class OrderConsumer(ILogger<OrderConsumer> logger) : IConsumer<PayByCard>
    {
        public Task Consume(ConsumeContext<PayByCard> context)
        {
            logger.LogInformation("handled order");

            return Task.CompletedTask;
        }
    }

    private sealed class StockConsumer(ILogger<StockConsumer> logger) : IConsumer<StockChanged>
    {
        public Task Consume(ConsumeContext<StockChanged> context)
        {
            logger.LogInformation("handled stock");

            return Task.CompletedTask;
        }
    }

    private sealed class FailingConsumer : IConsumer<CreatePaymentSession>
    {
        public Task Consume(ConsumeContext<CreatePaymentSession> context) => throw new InvalidOperationException("Stripe is down");
    }

    private sealed class FaultConsumer(ILogger<FaultConsumer> logger) : IConsumer<Fault<CreatePaymentSession>>
    {
        public Task Consume(ConsumeContext<Fault<CreatePaymentSession>> context)
        {
            logger.LogInformation("handled fault");

            return Task.CompletedTask;
        }
    }
}
