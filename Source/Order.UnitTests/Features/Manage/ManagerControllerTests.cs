using System.Reflection;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using Order.Api.Features.Manage;
using Order.Api.Features.Orders;

using Shared.Web;

using Shouldly;

using static Order.UnitTests.TestData;

namespace Order.UnitTests.Features.Manage;

[TestClass]
public sealed class ManagerControllerTests
{
    private readonly Mock<IManagerOrderService> orderService = new ();
    private ManagerOrderController sut = null!;

    [TestInitialize]
    public void SetUp()
    {
        // Problem builds its response with MVC's services.
        var services = new ServiceCollection().AddLogging().AddControllers().Services.BuildServiceProvider();
        sut = new ManagerOrderController(orderService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } },
        };
    }

    [TestMethod]
    [DataRow(typeof(ManagerOrderController))]
    [DataRow(typeof(ManagerReportController))]
    public void ManagerControllers_ShouldRequireAdminRole(Type controller)
    {
        // Arrange
        var openActions = controller.GetMethods().Where(method => method.GetCustomAttribute<AllowAnonymousAttribute>() is not null);

        // Act
        var authorize = controller.GetCustomAttribute<AuthorizeAttribute>();

        // Assert
        authorize.ShouldNotBeNull();
        authorize.Roles.ShouldBe(Roles.Admin);
        openActions.ShouldBeEmpty();
    }

    [TestMethod]
    public void OrderController_ShouldStayOpenToGuests()
    {
        // Arrange
        var controller = typeof(OrderController);

        // Act
        var authorize = controller.GetCustomAttribute<AuthorizeAttribute>();

        // Assert
        authorize.ShouldBeNull();
    }

    [TestMethod]
    public async Task Ship_ShouldReturnOrder()
    {
        // Arrange
        var order = Managed("Shipped");
        orderService.Setup(s => s.ShipAsync(1001, "33ABC", It.IsAny<CancellationToken>())).ReturnsAsync(order);

        // Act
        var result = await sut.Ship(1001, new ShipOrderRequest("33ABC"), CancellationToken.None);

        // Assert
        result.Value.ShouldBe(order);
    }

    [TestMethod]
    public async Task Ship_ShouldReturnNotFound_ForUnknownOrder()
    {
        // Arrange
        orderService.Setup(s => s.ShipAsync(1001, "33ABC", It.IsAny<CancellationToken>())).ReturnsAsync((ManagedOrder?)null);

        // Act
        var result = await sut.Ship(1001, new ShipOrderRequest("33ABC"), CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundResult>();
    }

    [TestMethod]
    public async Task MarkPaid_ShouldReturnOrder()
    {
        // Arrange
        var order = Managed("AwaitingPayment");
        orderService.Setup(s => s.MarkPaidAsync(1001, It.IsAny<CancellationToken>())).ReturnsAsync(order);

        // Act
        var result = await sut.MarkPaid(1001, CancellationToken.None);

        // Assert
        result.Value.ShouldBe(order);
    }

    [TestMethod]
    public async Task MarkPaid_ShouldReturnConflict_WhenOrderIsNotAwaitingPayment()
    {
        // Arrange
        orderService.Setup(s => s.MarkPaidAsync(1001, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Only an order awaiting payment can be marked paid."));

        // Act
        var result = await sut.MarkPaid(1001, CancellationToken.None);

        // Assert
        var conflict = result.Result.ShouldBeOfType<ObjectResult>();
        conflict.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        conflict.Value.ShouldBeOfType<ProblemDetails>().Detail.ShouldBe("Only an order awaiting payment can be marked paid.");
    }

    [TestMethod]
    public async Task Complete_ShouldReturnConflict_WhenStatusDoesNotAllowIt()
    {
        // Arrange
        orderService.Setup(s => s.CompleteAsync(1001, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("Only a shipped order can be marked done."));

        // Act
        var result = await sut.Complete(1001, CancellationToken.None);

        // Assert
        var conflict = result.Result.ShouldBeOfType<ObjectResult>();
        conflict.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        conflict.Value.ShouldBeOfType<ProblemDetails>().Detail.ShouldBe("Only a shipped order can be marked done.");
    }

    [TestMethod]
    [DataRow(true, typeof(NoContentResult))]
    [DataRow(false, typeof(NotFoundResult))]
    public async Task Delete_ShouldReturnNoContent_OrNotFound(bool found, Type expected)
    {
        // Arrange
        orderService.Setup(s => s.DeleteAsync(1001, It.IsAny<CancellationToken>())).ReturnsAsync(found);

        // Act
        var result = await sut.Delete(1001, CancellationToken.None);

        // Assert
        result.ShouldBeOfType(expected);
    }

    private static ManagedOrder Managed(string status) =>
        new (1001, Guid.NewGuid(), DateTime.UtcNow, status, null, "33ABC", null, null, Address(), [], 10m, 1m, 14m, 25m);
}
