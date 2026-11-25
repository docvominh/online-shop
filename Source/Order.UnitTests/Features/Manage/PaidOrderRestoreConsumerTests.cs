using MassTransit;
using MassTransit.Testing;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Order.Api;
using Order.Api.Features.Manage;

using Shared.Contracts;

using Shouldly;

using static Order.UnitTests.TestData;

namespace Order.UnitTests.Features.Manage;

[TestClass]
public sealed class PaidOrderRestoreConsumerTests
{
    private readonly OrderDbContext db = NewDb();

    [TestMethod]
    public async Task Consume_ShouldRestore_AnOrderDeletedBeforeItWasPaid()
    {
        // Arrange
        var order = NewOrder();
        order.Delete();
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        // Act
        await ConsumeAsync(new OrderPaid(order.Id));

        // Assert
        (await db.Orders.AsNoTracking().SingleAsync()).Deleted.ShouldBeFalse();
    }

    [TestMethod]
    public async Task Consume_ShouldLeaveAVisibleOrder_AsItIs()
    {
        // Arrange
        var order = NewOrder();
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        // Act
        await ConsumeAsync(new OrderPaid(order.Id));

        // Assert
        (await db.Orders.AsNoTracking().SingleAsync()).Deleted.ShouldBeFalse();
    }

    [TestMethod]
    public async Task Consume_ShouldDoNothing_ForAnUnknownOrder()
    {
        // Arrange
        var unknown = new OrderPaid(Guid.NewGuid());

        // Act
        await ConsumeAsync(unknown);

        // Assert
        (await db.Orders.AnyAsync()).ShouldBeFalse();
    }

    private async Task ConsumeAsync(OrderPaid message)
    {
        await using var provider = new ServiceCollection()
            .AddSingleton(db)
            .AddMassTransitTestHarness(bus => bus.AddConsumer<PaidOrderRestoreConsumer>())
            .BuildServiceProvider(true);

        var harness = provider.GetRequiredService<ITestHarness>();
        await harness.Start();

        await harness.Bus.Publish(message);

        (await harness.GetConsumerHarness<PaidOrderRestoreConsumer>().Consumed.Any<OrderPaid>()).ShouldBeTrue();
        (await harness.Published.Any<Fault<OrderPaid>>()).ShouldBeFalse();
        await harness.Stop();
    }
}
