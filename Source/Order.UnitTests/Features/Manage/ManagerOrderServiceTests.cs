using MassTransit;

using Microsoft.EntityFrameworkCore;

using Moq;

using Order.Api;
using Order.Api.Features.Manage;
using Order.Api.Saga;

using Shouldly;

using static Order.UnitTests.TestData;

namespace Order.UnitTests.Features.Manage;

[TestClass]
public sealed class ManagerOrderServiceTests
{
    private static readonly DateTimeOffset Now = new (2026, 3, 1, 0, 0, 0, TimeSpan.Zero);
    private readonly OrderDbContext db = NewDb();
    private readonly Mock<IPublishEndpoint> publishEndpoint = new ();
    private readonly Mock<TimeProvider> time = new ();
    private ManagerOrderService sut = null!;
    private int lastOrderNumber = 1000;

    [TestInitialize]
    public void SetUp()
    {
        time.Setup(t => t.GetUtcNow()).Returns(Now);
        sut = new ManagerOrderService(db, publishEndpoint.Object, time.Object);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldListNewestFirst_WithStatus_AndHideDeleted()
    {
        // Arrange
        var paid = await AddAsync(NewOrder("Ann"), "Paid", createdOn: Now.UtcDateTime.AddDays(-2));
        var newest = await AddAsync(NewOrder("Bob"), null, createdOn: Now.UtcDateTime.AddDays(-1));
        var deleted = await AddAsync(NewOrder("Cat"), "Paid");
        deleted.Delete();
        await db.SaveChangesAsync();

        // Act
        var orders = await sut.SearchAsync(null, CancellationToken.None);

        // Assert
        orders.Select(o => (o.OrderId, o.Status)).ShouldBe([(newest.Id, "Submitted"), (paid.Id, "Paid")]);
        orders[1].CustomerName.ShouldBe("Ann Lee");
        orders[1].Items.ShouldHaveSingleItem().ShouldBe(new OrderItemSummary("Cable", 1));
    }

    [TestMethod]
    public async Task SearchAsync_ShouldMatchOrderNumber_NameOrPostCode()
    {
        // Arrange
        var ann = await AddAsync(NewOrder("Ann", postCode: "3034"), "Paid");
        var bob = await AddAsync(NewOrder("Bob", postCode: "3000"), "Paid");

        // Act
        var byNumber = await sut.SearchAsync(bob.OrderNumber.ToString(), CancellationToken.None);
        var byName = await sut.SearchAsync(" ann lee ", CancellationToken.None);
        var byPostCode = await sut.SearchAsync("3034", CancellationToken.None);
        var none = await sut.SearchAsync("nobody", CancellationToken.None);

        // Assert
        byNumber.ShouldHaveSingleItem().OrderId.ShouldBe(bob.Id);
        byName.ShouldHaveSingleItem().OrderId.ShouldBe(ann.Id);
        byPostCode.ShouldHaveSingleItem().OrderId.ShouldBe(ann.Id);
        none.ShouldBeEmpty();
    }

    [TestMethod]
    public async Task SearchAsync_ShouldReturnAtMostMaxResults()
    {
        // Arrange
        for (var i = 0; i < IManagerOrderService.MaxResults + 1; i++)
        {
            db.Orders.Add(NewOrder());
        }

        await db.SaveChangesAsync();

        // Act
        var orders = await sut.SearchAsync("", CancellationToken.None);

        // Assert
        orders.Count.ShouldBe(IManagerOrderService.MaxResults);
    }

    [TestMethod]
    public async Task GetAsync_ShouldReturnNull_ForUnknownOrDeletedOrder()
    {
        // Arrange
        var deleted = await AddAsync(NewOrder(), "Paid");
        await sut.DeleteAsync(deleted.OrderNumber, CancellationToken.None);

        // Act
        var unknown = await sut.GetAsync(999_999, CancellationToken.None);
        var hidden = await sut.GetAsync(deleted.OrderNumber, CancellationToken.None);

        // Assert
        unknown.ShouldBeNull();
        hidden.ShouldBeNull();
    }

    [TestMethod]
    public async Task ShipAsync_ShouldShipPaidOrder_AndEmailCustomerOnce()
    {
        // Arrange
        var order = await AddAsync(NewOrder(), "Paid");

        // Act
        var shipped = await sut.ShipAsync(order.OrderNumber, "33ABC", CancellationToken.None);
        var corrected = await sut.ShipAsync(order.OrderNumber, "33XYZ", CancellationToken.None);

        // Assert
        shipped!.Status.ShouldBe("Shipped");
        shipped.ShippedOn.ShouldBe(Now.UtcDateTime);
        corrected!.TrackingNumber.ShouldBe("33XYZ");
        publishEndpoint.Verify(
            p => p.Publish(new OrderShipped(order.Id), It.IsAny<CancellationToken>()),
            Times.Once
        );
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("AwaitingPayment")]
    [DataRow("Cancelled")]
    public async Task ShipAsync_ShouldReject_OrderNotPaid(string? state)
    {
        // Arrange
        var order = await AddAsync(NewOrder(), state);

        // Act
        var ship = () => sut.ShipAsync(order.OrderNumber, "33ABC", CancellationToken.None);

        // Assert
        (await ship.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldBe("Only a paid order can be shipped.");
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task CompleteAsync_ShouldMarkShippedOrderDone()
    {
        // Arrange
        var order = await AddAsync(NewOrder(), "Paid");
        await sut.ShipAsync(order.OrderNumber, "33ABC", CancellationToken.None);

        // Act
        var done = await sut.CompleteAsync(order.OrderNumber, CancellationToken.None);

        // Assert
        done!.Status.ShouldBe("Done");
        done.CompletedOn.ShouldBe(Now.UtcDateTime);
    }

    [TestMethod]
    public async Task ChangeShippingAddressAsync_ShouldSaveNewAddress()
    {
        // Arrange
        var order = await AddAsync(NewOrder(), "Paid");

        // Act
        var changed = await sut.ChangeShippingAddressAsync(order.OrderNumber, Address(postCode: "3000"), CancellationToken.None);

        // Assert
        changed!.Customer.PostCode.ShouldBe("3000");
        (await db.Orders.AsNoTracking().SingleAsync()).Customer.PostCode.ShouldBe("3000");
    }

    [TestMethod]
    public async Task DeleteAsync_ShouldReturnFalse_ForUnknownOrder()
    {
        // Arrange
        const int unknown = 999_999;

        // Act
        var deleted = await sut.DeleteAsync(unknown, CancellationToken.None);

        // Assert
        deleted.ShouldBeFalse();
    }

    [TestMethod]
    public async Task RevenueAsync_ShouldSumPaidOrdersPerMelbourneMonth()
    {
        // Arrange
        // 28 Feb 14:00 UTC is 1 March 1am in Melbourne (UTC+11 in summer): March revenue.
        var march = await AddAsync(NewOrder(), "Paid", new DateTime(2026, 2, 28, 14, 0, 0, DateTimeKind.Utc));
        var january = await AddAsync(NewOrder(), "Paid", new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc));
        await AddAsync(NewOrder(), "Cancelled", new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc));
        // 31 Dec 2025 14:00 UTC is already 2026 in Melbourne.
        var newYear = await AddAsync(NewOrder(), "Paid", new DateTime(2025, 12, 31, 14, 0, 0, DateTimeKind.Utc));
        await AddAsync(NewOrder(), "Paid", new DateTime(2025, 12, 31, 12, 0, 0, DateTimeKind.Utc));

        // Act
        var revenue = await sut.RevenueAsync(2026, CancellationToken.None);

        // Assert
        revenue.Length.ShouldBe(12);
        revenue[0].ShouldBe(january.Total + newYear.Total);
        revenue[1].ShouldBe(0m);
        revenue[2].ShouldBe(march.Total);
    }

    private async Task<Api.Domain.Order> AddAsync(Api.Domain.Order order, string? state, DateTime? createdOn = null)
    {
        db.Orders.Add(order);
        // PostgreSQL numbers orders; the in-memory database doesn't.
        db.Entry(order).Property(o => o.OrderNumber).CurrentValue = ++lastOrderNumber;

        if (createdOn is { } date)
        {
            db.Entry(order).Property(o => o.CreatedOn).CurrentValue = date;
        }

        if (state is not null)
        {
            db.OrderStates.Add(new OrderState { CorrelationId = order.Id, CurrentState = state, CustomerEmail = order.CustomerEmail });
        }

        await db.SaveChangesAsync();

        return order;
    }
}
