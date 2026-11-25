using MassTransit;
using MassTransit.Testing;

using Microsoft.Extensions.DependencyInjection;

using Order.Api;
using Order.Api.Domain;
using Order.Api.Features.Products;

using Shared.Contracts;

using Shouldly;

using static Order.UnitTests.TestData;

namespace Order.UnitTests.Features;

[TestClass]
public sealed class OrderStockChangedConsumerTests
{
    private static readonly DateTimeOffset Now = new (2026, 11, 25, 9, 0, 0, TimeSpan.Zero);
    private static readonly Guid ProductId = Guid.NewGuid();
    private readonly OrderDbContext db = NewDb();

    [TestMethod]
    public async Task Consume_ShouldAddStock_SeenForTheFirstTime()
    {
        // Arrange
        var message = new StockChanged(ProductId, 5, Now);

        // Act
        await ConsumeAsync(message);

        // Assert
        var stock = db.Stocks.Single();
        stock.ProductId.ShouldBe(ProductId);
        stock.Available.ShouldBe(5);
        stock.ChangedOn.ShouldBe(Now);
    }

    [TestMethod]
    public async Task Consume_ShouldUpdateKnownStock_WithANewerCount()
    {
        // Arrange
        db.Stocks.Add(new ProductStock(ProductId, 5, Now));
        await db.SaveChangesAsync();

        // Act
        await ConsumeAsync(new StockChanged(ProductId, 0, Now.AddMinutes(1)));

        // Assert
        db.Stocks.Single().Available.ShouldBe(0);
    }

    [TestMethod]
    public async Task Consume_ShouldIgnore_AnOlderCountArrivingLate()
    {
        // Arrange
        db.Stocks.Add(new ProductStock(ProductId, 3, Now));
        await db.SaveChangesAsync();

        // Act
        await ConsumeAsync(new StockChanged(ProductId, 5, Now.AddMinutes(-1)));

        // Assert
        var stock = db.Stocks.Single();
        stock.Available.ShouldBe(3);
        stock.ChangedOn.ShouldBe(Now);
    }

    private async Task ConsumeAsync(StockChanged message)
    {
        await using var provider = new ServiceCollection()
            .AddSingleton(db)
            .AddMassTransitTestHarness(bus => bus.AddConsumer<OrderStockChangedConsumer>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(message);

        (await harness.GetConsumerHarness<OrderStockChangedConsumer>().Consumed.Any<StockChanged>()).ShouldBeTrue();
        (await harness.Published.Any<Fault<StockChanged>>()).ShouldBeFalse();
        await harness.Stop();
    }
}
