using System.Reflection;

using Inventory.Api.Domain;
using Inventory.Api.Features.Stock;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Moq;

using Shared.Web;

using Shouldly;

namespace Inventory.UnitTests.Features;

[TestClass]
public sealed class StockControllerTests
{
    private static readonly Guid Cable = Guid.NewGuid();
    private readonly Mock<IStockService> stockService = new ();
    private StockController sut = null!;

    [TestInitialize]
    public void SetUp()
    {
        // ValidationProblem and Problem build their responses with MVC's services.
        var services = new ServiceCollection().AddLogging().AddControllers().Services.BuildServiceProvider();
        sut = new StockController(stockService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { RequestServices = services } },
        };
    }

    [TestMethod]
    public void Controller_ShouldRequireAdminRole()
    {
        // Arrange
        var controller = typeof(StockController);

        // Act
        var authorize = controller.GetCustomAttribute<AuthorizeAttribute>();

        // Assert
        authorize.ShouldNotBeNull();
        authorize.Roles.ShouldBe(Roles.Admin);
        controller.GetMethods().ShouldNotContain(method => method.GetCustomAttribute<AllowAnonymousAttribute>() != null);
    }

    [TestMethod]
    public async Task GetAll_ShouldReturnEveryStockRecord()
    {
        // Arrange
        var item = new StockItem(Cable, 5);
        item.Reserve(2);
        stockService.Setup(s => s.GetAllAsync(It.IsAny<CancellationToken>())).ReturnsAsync([item]);

        // Act
        var stock = await sut.GetAll(CancellationToken.None);

        // Assert
        stock.ShouldBe([new StockResponse(Cable, 5, 2, 3)]);
    }

    [TestMethod]
    public async Task Get_ShouldReturnNotFound_ForProductWithoutStockRecord()
    {
        // Arrange
        stockService.Setup(s => s.GetAsync(Cable, It.IsAny<CancellationToken>())).ReturnsAsync((StockItem?)null);

        // Act
        var result = await sut.Get(Cable, CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundResult>();
    }

    [TestMethod]
    public async Task Set_ShouldReturnUpdatedStock()
    {
        // Arrange
        stockService.Setup(s => s.SetOnHandAsync(Cable, 9, It.IsAny<CancellationToken>())).ReturnsAsync(new StockItem(Cable, 9));

        // Act
        var result = await sut.Set(Cable, new SetStockRequest(9), CancellationToken.None);

        // Assert
        result.Value.ShouldBe(new StockResponse(Cable, 9, 0, 9));
    }

    [TestMethod]
    public async Task Set_ShouldReturnValidationProblem_WhenBelowReserved()
    {
        // Arrange
        stockService.Setup(s => s.SetOnHandAsync(Cable, 1, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("2 units are reserved"));

        // Act
        var result = await sut.Set(Cable, new SetStockRequest(1), CancellationToken.None);

        // Assert
        var problem = result.Result.ShouldBeOfType<BadRequestObjectResult>().Value.ShouldBeOfType<ValidationProblemDetails>();
        problem.Errors[nameof(SetStockRequest.OnHand)].ShouldBe(["2 units are reserved"]);
    }

    [TestMethod]
    public async Task Set_ShouldReturnConflict_WhenStockChangedWhileSaving()
    {
        // Arrange
        stockService.Setup(s => s.SetOnHandAsync(Cable, 4, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new DbUpdateConcurrencyException());

        // Act
        var result = await sut.Set(Cable, new SetStockRequest(4), CancellationToken.None);

        // Assert
        var conflict = result.Result.ShouldBeOfType<ObjectResult>();
        conflict.StatusCode.ShouldBe(StatusCodes.Status409Conflict);
        conflict.Value.ShouldBeOfType<ProblemDetails>().Detail.ShouldBe(StockController.ChangedWhileEditing);
    }
}
