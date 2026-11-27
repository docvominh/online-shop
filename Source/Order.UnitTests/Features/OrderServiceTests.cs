using MassTransit;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

using Moq;

using Order.Api;
using Order.Api.Domain;
using Order.Api.Features.Orders;
using Order.Api.Saga;

using Shared.Contracts;

using Shouldly;

using static Order.UnitTests.TestData;

namespace Order.UnitTests.Features;

[TestClass]
public sealed class OrderServiceTests
{
    private static readonly Guid Cable = Guid.NewGuid();
    private static readonly Guid Switch = Guid.NewGuid();
    private static readonly Guid Retired = Guid.NewGuid();
    private readonly OrderDbContext db = NewDb();
    private readonly Mock<IPublishEndpoint> publishEndpoint = new ();
    private OrderService sut = null!;

    [TestInitialize]
    public async Task SetUpAsync()
    {
        db.Products.AddRange(NewProduct(Cable, "Cable", 25m), NewProduct(Switch, "Switch", 12.5m), NewProduct(Retired, "Old", 5m, published: false));
        db.Stocks.AddRange(new ProductStock(Cable, 10, DateTimeOffset.UtcNow), new ProductStock(Switch, 3, DateTimeOffset.UtcNow));
        await db.SaveChangesAsync();
        sut = new OrderService(db, publishEndpoint.Object, NullLogger<OrderService>.Instance);
    }

    [TestMethod]
    public async Task QuoteAsync_ShouldPriceCartInCartOrder_WithGstAndShipping()
    {
        // Arrange
        CartItem[] items = [new (Switch, 2), new (Cable, 1), new (Switch, 1)];

        // Act
        var quote = await sut.QuoteAsync(items, CancellationToken.None);

        // Assert
        quote.Items.Select(l => (l.ProductId, l.Quantity, l.Subtotal)).ShouldBe([(Switch, 3, 37.5m), (Cable, 1, 25m)]);
        quote.Items[1].FriendlyUrl.ShouldBe("cable");
        quote.Items.Select(l => l.Available).ShouldBe([3, 10]);
        quote.Subtotal.ShouldBe(62.5m);
        quote.GstTax.ShouldBe(6.25m);
        quote.ShippingFee.ShouldBe(14m);
        quote.Total.ShouldBe(82.75m);
    }

    [TestMethod]
    public async Task QuoteAsync_ShouldLeaveOut_UnknownAndUnpublishedProducts()
    {
        // Arrange
        CartItem[] items = [new (Cable, 1), new (Guid.NewGuid(), 1), new (Retired, 1)];

        // Act
        var quote = await sut.QuoteAsync(items, CancellationToken.None);

        // Assert
        quote.Items.ShouldHaveSingleItem().ProductId.ShouldBe(Cable);
        quote.Subtotal.ShouldBe(25m);
    }

    [TestMethod]
    public async Task CheckoutAsync_ShouldSaveOrderWithCurrentPrices_AndStartSagaForFullTotal()
    {
        // Arrange
        var request = new CheckoutRequest([new CartItem(Cable, 1), new CartItem(Switch, 2), new CartItem(Cable, 1)], Address(email: " a@shop.test "));

        // Act
        var orderId = await sut.CheckoutAsync(request, CancellationToken.None);

        // Assert
        var order = await db.Orders.SingleAsync(o => o.Id == orderId);
        order.Customer.Email.ShouldBe("a@shop.test");
        order.Customer.State.ShouldBe("VIC");
        order.Total.ShouldBe(96.5m); // 75 + 7.50 GST + 14 shipping
        order.Lines.Select(l => (l.ProductId, l.Quantity)).ShouldBe([(Cable, 2), (Switch, 2)], ignoreOrder: true);
        publishEndpoint.Verify(
            p => p.Publish(
                It.Is<OrderSubmitted>(m => m.OrderId == orderId && m.CustomerEmail == "a@shop.test" && m.Total == 96.5m && m.Lines.Count == 2),
                It.IsAny<CancellationToken>()
            ),
            Times.Once
        );
    }

    [TestMethod]
    [DynamicData(nameof(UnavailableProducts))]
    public async Task CheckoutAsync_ShouldReject_UnavailableProduct_WithoutSavingOrPublishing(Guid unavailable)
    {
        // Arrange
        var request = new CheckoutRequest([new CartItem(Cable, 1), new CartItem(unavailable, 1)], Address());

        // Act
        var checkout = () => sut.CheckoutAsync(request, CancellationToken.None);

        // Assert
        await checkout.ShouldThrowAsync<UnavailableProductsException>();
        (await db.Orders.AnyAsync()).ShouldBeFalse();
        publishEndpoint.VerifyNoOtherCalls();
    }

    public static IEnumerable<object[]> UnavailableProducts => [[Guid.NewGuid()], [Retired]];

    [TestMethod]
    public async Task QuoteAsync_ShouldStillPriceAShortLine_WithWhatIsAvailable()
    {
        // Arrange
        CartItem[] items = [new (Switch, 5)];

        // Act
        var quote = await sut.QuoteAsync(items, CancellationToken.None);

        // Assert
        var line = quote.Items.ShouldHaveSingleItem();
        line.Quantity.ShouldBe(5);
        line.Available.ShouldBe(3);
    }

    [TestMethod]
    public async Task CheckoutAsync_ShouldAccept_ExactlyWhatIsAvailable()
    {
        // Arrange
        var request = new CheckoutRequest([new CartItem(Switch, 2), new CartItem(Switch, 1)], Address());

        // Act
        var orderId = await sut.CheckoutAsync(request, CancellationToken.None);

        // Assert
        (await db.Orders.SingleAsync()).Id.ShouldBe(orderId);
    }

    [TestMethod]
    public async Task CheckoutAsync_ShouldReject_MoreThanIsAvailable_WithoutSavingOrPublishing()
    {
        // Arrange
        var request = new CheckoutRequest([new CartItem(Cable, 1), new CartItem(Switch, 4)], Address());

        // Act
        var checkout = () => sut.CheckoutAsync(request, CancellationToken.None);

        // Assert
        (await checkout.ShouldThrowAsync<OutOfStockException>()).Message.ShouldBe("Not enough stock for: Switch. Please review your cart.");
        (await db.Orders.AnyAsync()).ShouldBeFalse();
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task CheckoutAsync_ShouldReject_ProductWithoutStock()
    {
        // Arrange
        var noStock = Guid.NewGuid();
        db.Products.Add(NewProduct(noStock, "Breaker"));
        await db.SaveChangesAsync();
        var request = new CheckoutRequest([new CartItem(noStock, 1)], Address());

        // Act
        var checkout = () => sut.CheckoutAsync(request, CancellationToken.None);

        // Assert
        (await checkout.ShouldThrowAsync<OutOfStockException>()).Message.ShouldContain("Breaker");
    }

    [TestMethod]
    public async Task GetAsync_ShouldReturnSagaStatus_CustomerAndLines()
    {
        // Arrange
        var orderId = await sut.CheckoutAsync(new CheckoutRequest([new CartItem(Cable, 1)], Address()), CancellationToken.None);
        db.OrderStates.Add(new OrderState
            {
                CorrelationId = orderId, CurrentState = "AwaitingPayment", CustomerEmail = "a@shop.test", Total = 41.5m, PaymentUrl = "https://pay"
            }
        );
        await db.SaveChangesAsync();

        // Act
        var order = await sut.GetAsync(orderId, CancellationToken.None);

        // Assert
        order.ShouldNotBeNull();
        order.Status.ShouldBe("AwaitingPayment");
        order.PaymentUrl.ShouldBe("https://pay");
        order.Customer.ShouldBe(new OrderCustomer("Ann Lee", "+61 481 815 959", "a@shop.test", "1 Main St, Avondale Heights, VIC 3034, Australia"));
        order.Items.Single().ShouldBe(new CartLine(Cable, "cable", "Cable", $"https://img/{Cable}.png", false, 25m, 1, 25m));
        (order.Subtotal, order.GstTax, order.ShippingFee, order.Total).ShouldBe((25m, 2.5m, 14m, 41.5m));
    }

    [TestMethod]
    public async Task GetAsync_ShouldReportSubmitted_BeforeSagaStarts()
    {
        // Arrange
        var orderId = await sut.CheckoutAsync(new CheckoutRequest([new CartItem(Cable, 1)], Address()), CancellationToken.None);

        // Act
        var order = await sut.GetAsync(orderId, CancellationToken.None);

        // Assert
        order.ShouldNotBeNull();
        order.Status.ShouldBe("Submitted");
        order.PaymentUrl.ShouldBeNull();
    }

    [TestMethod]
    public async Task PayByCardAsync_ShouldAskTheSagaForACardSession_WhileAwaitingPayment()
    {
        // Arrange
        var orderId = await CheckoutInStateAsync("AwaitingPayment");

        // Act
        var result = await sut.PayByCardAsync(orderId, CancellationToken.None);

        // Assert
        result.ShouldBe(PayByCardResult.Requested);
        publishEndpoint.Verify(p => p.Publish(new PayByCard(orderId), It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("Submitted")]
    [DataRow("Cancelling")]
    [DataRow("Paid")]
    [DataRow("Cancelled")]
    public async Task PayByCardAsync_ShouldRefuse_AnOrderNotAwaitingPayment(string? state)
    {
        // Arrange
        var orderId = await CheckoutInStateAsync(state);

        // Act
        var result = await sut.PayByCardAsync(orderId, CancellationToken.None);

        // Assert
        result.ShouldBe(PayByCardResult.NotAwaitingPayment);
        publishEndpoint.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task PayByCardAsync_ShouldNotFind_AnUnknownOrder()
    {
        // Arrange
        var orderId = Guid.NewGuid();

        // Act
        var result = await sut.PayByCardAsync(orderId, CancellationToken.None);

        // Assert
        result.ShouldBe(PayByCardResult.NotFound);
        publishEndpoint.VerifyNoOtherCalls();
    }

    // A placed order whose saga is in the given state (none yet when null).
    private async Task<Guid> CheckoutInStateAsync(string? state)
    {
        var orderId = await sut.CheckoutAsync(new CheckoutRequest([new CartItem(Cable, 1)], Address()), CancellationToken.None);

        if (state is not null)
        {
            db.OrderStates.Add(new OrderState { CorrelationId = orderId, CurrentState = state, CustomerEmail = "a@shop.test", Total = 41.5m });
            await db.SaveChangesAsync();
        }

        publishEndpoint.Invocations.Clear();

        return orderId;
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
