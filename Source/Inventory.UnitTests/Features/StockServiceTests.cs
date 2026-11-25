using Inventory.Api;
using Inventory.Api.Domain;
using Inventory.Api.Features.Stock;

using MassTransit;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;

using Moq;

using Shared.Contracts;

using Shouldly;

namespace Inventory.UnitTests.Features;

[TestClass]
public sealed class StockServiceTests
{
    private static readonly Guid Cable = Guid.NewGuid();
    private static readonly Guid Switch = Guid.NewGuid();
    private readonly Guid orderId = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new (2026, 11, 25, 9, 0, 0, TimeSpan.Zero);
    private readonly InventoryDbContext db = new (new DbContextOptionsBuilder<InventoryDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
    private readonly Mock<IPublishEndpoint> publishEndpoint = new ();
    private readonly List<StockChanged> published = [];
    private StockService sut = null!;

    [TestInitialize]
    public async Task SetUpAsync()
    {
        db.StockItems.AddRange(new StockItem(Cable, 5), new StockItem(Switch, 1));
        await db.SaveChangesAsync();
        publishEndpoint
            .Setup(p => p.Publish(It.IsAny<StockChanged>(), It.IsAny<CancellationToken>()))
            .Callback<StockChanged, CancellationToken>((message, _) => published.Add(message));
        sut = new StockService(db, publishEndpoint.Object, new FakeTimeProvider(Now), NullLogger<StockService>.Instance);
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
        published.ShouldBe([new StockChanged(Cable, 3, Now), new StockChanged(Switch, 0, Now)], ignoreOrder: true);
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
        published.ShouldBeEmpty();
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

        published.Clear();

        // Act
        await sut.ConfirmAsync(orderId, CancellationToken.None);

        // Assert
        var cable = await ItemAsync(Cable);
        cable.OnHand.ShouldBe(3);
        cable.Reserved.ShouldBe(0);
        (await db.Reservations.AnyAsync()).ShouldBeFalse();
        // Reserved units left on hand too: what's available didn't change.
        published.ShouldBeEmpty();
    }

    [TestMethod]
    public async Task ReleaseAsync_ShouldMakeUnitsAvailableAgain()
    {
        // Arrange
        await sut.ReserveAsync(orderId, [new StockLine(Cable, 2)], CancellationToken.None);

        published.Clear();

        // Act
        await sut.ReleaseAsync(orderId, CancellationToken.None);

        // Assert
        var cable = await ItemAsync(Cable);
        cable.OnHand.ShouldBe(5);
        cable.Available.ShouldBe(5);
        (await db.Reservations.AnyAsync()).ShouldBeFalse();
        published.ShouldBe([new StockChanged(Cable, 5, Now)]);
    }

    [TestMethod]
    public async Task ReleaseAsync_ShouldDoNothing_ForOrderWithoutReservation()
    {
        // Arrange
        await sut.ReserveAsync(orderId, [new StockLine(Cable, 2)], CancellationToken.None);

        published.Clear();

        // Act
        await sut.ReleaseAsync(Guid.NewGuid(), CancellationToken.None);

        // Assert
        (await ItemAsync(Cable)).Reserved.ShouldBe(2);
        published.ShouldBeEmpty();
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
        published.ShouldBe([new StockChanged(productId, 7, Now)]);
    }

    [TestMethod]
    public async Task SetOnHandAsync_ShouldPublishWhatIsAvailable_NotOnHand()
    {
        // Arrange
        await sut.ReserveAsync(orderId, [new StockLine(Cable, 2)], CancellationToken.None);
        published.Clear();

        // Act
        await sut.SetOnHandAsync(Cable, 10, CancellationToken.None);

        // Assert
        published.ShouldBe([new StockChanged(Cable, 8, Now)]);
    }

    [TestMethod]
    public async Task SetOnHandAsync_ShouldReject_ValueBelowReserved()
    {
        // Arrange
        await sut.ReserveAsync(orderId, [new StockLine(Cable, 4)], CancellationToken.None);

        published.Clear();

        // Act
        var set = () => sut.SetOnHandAsync(Cable, 3, CancellationToken.None);

        // Assert
        await set.ShouldThrowAsync<InvalidOperationException>();
        published.ShouldBeEmpty();
    }

    private Task<StockItem> ItemAsync(Guid productId) => db.StockItems.AsNoTracking().SingleAsync(i => i.ProductId == productId);
}
