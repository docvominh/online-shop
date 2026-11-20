using Inventory.Api.Features.Stock;

using MassTransit;
using MassTransit.Testing;

using Microsoft.Extensions.DependencyInjection;

using Moq;

using Shared.Contracts;

using Shouldly;

namespace Inventory.UnitTests.Features;

[TestClass]
public sealed class ReserveStockConsumerTests
{
    private readonly Guid orderId = Guid.NewGuid();
    private readonly Mock<IStockService> stockService = new ();

    [TestMethod]
    public async Task Consume_ShouldPublishStockReserved_WhenReserved()
    {
        // Arrange
        stockService.Setup(s => s.ReserveAsync(orderId, It.IsAny<IReadOnlyList<StockLine>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((string?)null);

        // Act
        var harness = await ConsumeAsync(new ReserveStock(orderId, [new StockLine(Guid.NewGuid(), 1)]));

        // Assert
        (await harness.Published.Any<StockReserved>(m => m.Context.Message.OrderId == orderId)).ShouldBeTrue();
        (await harness.Published.Any<StockReservationFailed>()).ShouldBeFalse();
    }

    [TestMethod]
    public async Task Consume_ShouldPublishReservationFailed_WithReason()
    {
        // Arrange
        stockService.Setup(s => s.ReserveAsync(orderId, It.IsAny<IReadOnlyList<StockLine>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync("Not enough stock");

        // Act
        var harness = await ConsumeAsync(new ReserveStock(orderId, [new StockLine(Guid.NewGuid(), 1)]));

        // Assert
        (await harness.Published.Any<StockReservationFailed>(m => m.Context.Message.Reason == "Not enough stock")).ShouldBeTrue();
        (await harness.Published.Any<StockReserved>()).ShouldBeFalse();
    }

    private async Task<ITestHarness> ConsumeAsync(ReserveStock message)
    {
        var provider = new ServiceCollection()
            .AddSingleton(stockService.Object)
            .AddMassTransitTestHarness(bus =>
                {
                    bus.SetTestTimeouts(testInactivityTimeout: TimeSpan.FromMilliseconds(500));
                    bus.AddConsumer<ReserveStockConsumer>();
                }
            )
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();
        await harness.Bus.Publish(message);
        (await harness.GetConsumerHarness<ReserveStockConsumer>().Consumed.Any<ReserveStock>()).ShouldBeTrue();

        return harness;
    }
}
