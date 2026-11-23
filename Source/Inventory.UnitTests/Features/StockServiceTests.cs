using Inventory.Api;
using Inventory.Api.Domain;
using Inventory.Api.Features.Stock;

using Microsoft.EntityFrameworkCore;

using Shared.Contracts;

using Shouldly;

namespace Inventory.UnitTests.Features;

[TestClass]
public sealed class StockServiceTests
{
    private static readonly Guid Cable = Guid.NewGuid();
    private static readonly Guid Switch = Guid.NewGuid();
    private readonly Guid orderId = Guid.NewGuid();
    private readonly InventoryDbContext db = new (new DbContextOptionsBuilder<InventoryDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private StockService sut = null!;

    [TestInitialize]
    public async Task SetUpAsync()
    {
        db.StockItems.AddRange(new StockItem(Cable, 5), new StockItem(Switch, 1));
        await db.SaveChangesAsync();
        sut = new StockService(db);
    }

    [TestMethod]
    public async Task ReserveAsync_ShouldReserveEveryLine()
    {
        // Arrange
        StockLine[] lines = [new (Cable, 2), new (Switch, 1)];

        // Act
        var failure = await sut.ReserveAsync(orderId, lines, CancellationToken.None);

        // Assert
        failure.ShouldBeNull();
        (await ItemAsync(Cable)).Reserved.ShouldBe(2);
        (await ItemAsync(Switch)).Reserved.ShouldBe(1);
        (await db.Reservations.CountAsync(r => r.OrderId == orderId)).ShouldBe(2);
    }

    [TestMethod]
    public async Task ReserveAsync_ShouldReserveNothing_WhenOneLineIsShort()
    {
        // Arrange
        StockLine[] lines = [new (Cable, 2), new (Switch, 2)];

        // Act
        var failure = await sut.ReserveAsync(orderId, lines, CancellationToken.None);

        // Assert
        failure.ShouldBe($"Not enough stock for product {Switch}.");
        (await ItemAsync(Cable)).Reserved.ShouldBe(0);
        (await db.Reservations.AnyAsync()).ShouldBeFalse();
    }

    [TestMethod]
    public async Task ReserveAsync_ShouldFail_ForProductWithoutStockRecord()
    {
        // Arrange
        var unknown = Guid.NewGuid();

        // Act
        var failure = await sut.ReserveAsync(orderId, [new StockLine(unknown, 1)], CancellationToken.None);

        // Assert
        failure.ShouldBe($"Not enough stock for product {unknown}.");
    }

    [TestMethod]
    public async Task ReserveAsync_ShouldNotReserveTwice_ForRepeatedRequest()
    {
        // Arrange
        StockLine[] lines = [new (Cable, 2)];
        await sut.ReserveAsync(orderId, lines, CancellationToken.None);

        // Act
        var failure = await sut.ReserveAsync(orderId, lines, CancellationToken.None);

        // Assert
        failure.ShouldBeNull();
        (await ItemAsync(Cable)).Reserved.ShouldBe(2);
    }

    [TestMethod]
    public async Task ConfirmAsync_ShouldTakeReservedUnitsOutOfStock()
    {
        // Arrange
        await sut.ReserveAsync(orderId, [new StockLine(Cable, 2)], CancellationToken.None);

        // Act
        await sut.ConfirmAsync(orderId, CancellationToken.None);

        // Assert
        var cable = await ItemAsync(Cable);
        cable.OnHand.ShouldBe(3);
        cable.Reserved.ShouldBe(0);
        (await db.Reservations.AnyAsync()).ShouldBeFalse();
    }

    [TestMethod]
    public async Task ReleaseAsync_ShouldMakeUnitsAvailableAgain()
    {
        // Arrange
        await sut.ReserveAsync(orderId, [new StockLine(Cable, 2)], CancellationToken.None);

        // Act
        await sut.ReleaseAsync(orderId, CancellationToken.None);

        // Assert
        var cable = await ItemAsync(Cable);
        cable.OnHand.ShouldBe(5);
        cable.Available.ShouldBe(5);
        (await db.Reservations.AnyAsync()).ShouldBeFalse();
    }

    [TestMethod]
    public async Task ReleaseAsync_ShouldDoNothing_ForOrderWithoutReservation()
    {
        // Arrange
        await sut.ReserveAsync(orderId, [new StockLine(Cable, 2)], CancellationToken.None);

        // Act
        await sut.ReleaseAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        (await ItemAsync(Cable)).Reserved.ShouldBe(2);
    }

    [TestMethod]
    public async Task GetAllAsync_ShouldReturnEveryStockRecord()
    {
        // Arrange
        await sut.ReserveAsync(orderId, [new StockLine(Cable, 2)], CancellationToken.None);

        // Act
        var items = await sut.GetAllAsync(CancellationToken.None);

        // Assert
        items.Select(i => (i.ProductId, i.OnHand, i.Reserved)).ShouldBe([(Cable, 5, 2), (Switch, 1, 0)], ignoreOrder: true);
    }

    [TestMethod]
    public async Task SetOnHandAsync_ShouldCreateStockRecord_ForNewProduct()
    {
        // Arrange
        var productId = Guid.NewGuid();

        // Act
        await sut.SetOnHandAsync(productId, 7, CancellationToken.None);

        // Assert
        (await ItemAsync(productId)).OnHand.ShouldBe(7);
    }

    [TestMethod]
    public async Task SetOnHandAsync_ShouldReject_ValueBelowReserved()
    {
        // Arrange
        await sut.ReserveAsync(orderId, [new StockLine(Cable, 4)], CancellationToken.None);

        // Act
        var set = () => sut.SetOnHandAsync(Cable, 3, CancellationToken.None);

        // Assert
        await set.ShouldThrowAsync<InvalidOperationException>();
    }

    private Task<StockItem> ItemAsync(Guid productId) => db.StockItems.AsNoTracking().SingleAsync(i => i.ProductId == productId);
}
