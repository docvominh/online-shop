using MassTransit;

using Microsoft.EntityFrameworkCore;

using Moq;

using Order.Api;
using Order.Api.Domain;
using Order.Api.Features.Orders;
using Order.Api.Saga;

using Shared.Contracts;

using Shouldly;

namespace Order.UnitTests.Features;

[TestClass]
public sealed class OrderServiceTests
{
    private static readonly Guid Cable = Guid.NewGuid();
    private static readonly Guid Switch = Guid.NewGuid();
    private readonly OrderDbContext db = TestDb.Create();
    private readonly Mock<IPublishEndpoint> publishEndpoint = new ();
    private OrderService sut = null!;

    [TestInitialize]
    public async Task SetUpAsync()
    {
        db.Products.AddRange(new Product(Cable, "Cable", 25m), new Product(Switch, "Switch", 12.5m));
        await db.SaveChangesAsync();
        sut = new OrderService(db, publishEndpoint.Object);
    }

    [TestMethod]
    public async Task CheckoutAsync_ShouldSaveOrderWithCurrentPrices_AndStartSaga()
    {
        // Arrange
        var request = new CheckoutRequest(" a@shop.test ", [new CartItem(Cable, 1), new CartItem(Switch, 2), new CartItem(Cable, 1)]);

        // Act
        var orderId = await sut.CheckoutAsync(request, CancellationToken.None);

        // Assert
        var order = await db.Orders.SingleAsync(o => o.Id == orderId);
        order.CustomerEmail.ShouldBe("a@shop.test");
        order.Total.ShouldBe(75m);
        order.Lines.Select(l => (l.ProductId, l.Quantity)).ShouldBe([(Cable, 2), (Switch, 2)], ignoreOrder: true);
        publishEndpoint.Verify(
            p => p.Publish(
                It.Is<OrderSubmitted>(m => m.OrderId == orderId && m.Total == 75m && m.Lines.Count == 2),
                It.IsAny<CancellationToken>()
            ),
            Times.Once
        );
    }

    [TestMethod]
    public async Task CheckoutAsync_ShouldReject_UnknownProduct_WithoutSavingOrPublishing()
    {
        // Arrange
        var request = new CheckoutRequest("a@shop.test", [new CartItem(Cable, 1), new CartItem(Guid.NewGuid(), 1)]);

        // Act
        var checkout = () => sut.CheckoutAsync(request, CancellationToken.None);

        // Assert
        await checkout.ShouldThrowAsync<UnavailableProductsException>();
        (await db.Orders.AnyAsync()).ShouldBeFalse();
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task GetAsync_ShouldReturnSagaStatusAndPaymentUrl()
    {
        // Arrange
        var orderId = await sut.CheckoutAsync(new CheckoutRequest("a@shop.test", [new CartItem(Cable, 1)]), CancellationToken.None);
        db.OrderStates.Add(new OrderState
            {
                CorrelationId = orderId, CurrentState = "AwaitingPayment", CustomerEmail = "a@shop.test", Total = 25m, PaymentUrl = "https://pay"
            }
        );
        await db.SaveChangesAsync();

        // Act
        var order = await sut.GetAsync(orderId, CancellationToken.None);

        // Assert
        order.ShouldNotBeNull();
        order.Status.ShouldBe("AwaitingPayment");
        order.PaymentUrl.ShouldBe("https://pay");
        order.Lines.Single().ShouldBe(new OrderLineResponse(Cable, "Cable", 25m, 1));
    }

    [TestMethod]
    public async Task GetAsync_ShouldReportSubmitted_BeforeSagaStarts()
    {
        // Arrange
        var orderId = await sut.CheckoutAsync(new CheckoutRequest("a@shop.test", [new CartItem(Cable, 1)]), CancellationToken.None);

        // Act
        var order = await sut.GetAsync(orderId, CancellationToken.None);

        // Assert
        order.ShouldNotBeNull();
        order.Status.ShouldBe("Submitted");
        order.PaymentUrl.ShouldBeNull();
    }

    [TestMethod]
    public async Task GetAsync_ShouldReturnNull_ForUnknownOrder()
    {
        // Arrange
        var orderId = Guid.NewGuid();

        // Act
        var order = await sut.GetAsync(orderId, CancellationToken.None);

        // Assert
        order.ShouldBeNull();
    }
}

internal static class TestDb
{
    public static OrderDbContext Create() =>
        new (new DbContextOptionsBuilder<OrderDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
}
