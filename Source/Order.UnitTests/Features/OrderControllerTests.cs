using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using Order.Api.Features.Orders;

using Shouldly;

using static Order.UnitTests.TestData;

namespace Order.UnitTests.Features;

[TestClass]
public sealed class OrderControllerTests
{
    private readonly Mock<IOrderService> orderService = new ();
    private readonly CheckoutRequest request = new ([new CartItem(Guid.NewGuid(), 1)], Address());
    private OrderController sut = null!;

    [TestInitialize]
    public void SetUp()
    {
        // ValidationProblem builds its response with MVC's services.
        var services = new ServiceCollection().AddLogging().AddControllers().Services.BuildServiceProvider();
        sut = new OrderController(orderService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } },
        };
    }

    [TestMethod]
    public async Task Checkout_ShouldAccept_AndPointToTheOrder()
    {
        // Arrange
        var orderId = Guid.NewGuid();
        orderService.Setup(s => s.CheckoutAsync(request, It.IsAny<CancellationToken>())).ReturnsAsync(orderId);

        // Act
        var result = await sut.Checkout(request, CancellationToken.None);

        // Assert
        result.ShouldBeOfType<AcceptedAtActionResult>().Value.ShouldBe(new CheckoutResponse(orderId));
    }

    [TestMethod]
    [DynamicData(nameof(CartProblems))]
    public async Task Checkout_ShouldReturnValidationProblemOnItems_WhenCartCantBeBought(Exception problem)
    {
        // Arrange
        orderService.Setup(s => s.CheckoutAsync(request, It.IsAny<CancellationToken>())).ThrowsAsync(problem);

        // Act
        var result = await sut.Checkout(request, CancellationToken.None);

        // Assert
        var details = result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBeOfType<ValidationProblemDetails>();
        details.Errors[nameof(CheckoutRequest.Items)].ShouldBe([problem.Message]);
    }

    [TestMethod]
    [DataRow(true, typeof(AcceptedResult))]
    [DataRow(false, typeof(NotFoundResult))]
    public async Task PayByCard_ShouldAccept_OrNotFindTheOrder(bool found, Type expected)
    {
        // Arrange
        var orderId = Guid.NewGuid();
        orderService.Setup(s => s.PayByCardAsync(orderId, It.IsAny<CancellationToken>())).ReturnsAsync(found);

        // Act
        var result = await sut.PayByCard(orderId, CancellationToken.None);

        // Assert
        result.ShouldBeOfType(expected);
    }

    public static IEnumerable<object[]> CartProblems => [[new UnavailableProductsException()], [new OutOfStockException(["Switch"])]];
}
