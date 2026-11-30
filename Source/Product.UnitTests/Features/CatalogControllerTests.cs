using System.Security.Claims;

using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

using Moq;

using Product.Api.Features.Catalog;

using Shared.Web;

using Shouldly;

namespace Product.UnitTests.Features;

[TestClass]
public sealed class CatalogControllerTests
{
    private readonly Mock<ICatalogService> catalogService = new ();
    private readonly Mock<ILaptopCatalogService> laptopCatalogService = new ();

    [TestMethod]
    [DataRow(Roles.Admin, true)]
    [DataRow("Customer", false)]
    [DataRow(null, false)]
    public async Task Get_ShouldIncludeDrafts_OnlyForAdmins(string? role, bool includeDrafts)
    {
        // Arrange
        var sut = Controller(role);
        catalogService.Setup(s => s.GetAsync("busbar", It.IsAny<bool>(), It.IsAny<CancellationToken>())).ReturnsAsync((ProductDetail?)null);

        // Act
        var result = await sut.Get("busbar", CancellationToken.None);

        // Assert
        result.Result.ShouldBeOfType<NotFoundResult>();
        catalogService.Verify(s => s.GetAsync("busbar", includeDrafts, It.IsAny<CancellationToken>()), Times.Once);
    }

    [TestMethod]
    public async Task Laptops_ShouldPassTheQueryToTheService()
    {
        // Arrange
        var sut = Controller(null);
        var query = new LaptopQuery(ChipMakers: ["Intel"], YearFrom: 2006);
        var page = new LaptopPage([], 0, 1, 24, new LaptopFacets([], [], [], [], [], [], null, null, null));
        laptopCatalogService.Setup(s => s.SearchAsync(query, It.IsAny<CancellationToken>())).ReturnsAsync(page);

        // Act
        var result = await sut.Laptops(query, CancellationToken.None);

        // Assert
        result.ShouldBeSameAs(page);
    }

    // A guest has no identity; a signed-in user carries roles in the `roles` claim (see AddAccessTokens).
    private CatalogController Controller(string? role)
    {
        var identity = role is null ? new ClaimsIdentity() : new ClaimsIdentity([new Claim("roles", role)], "Bearer", "name", "roles");

        return new CatalogController(catalogService.Object, laptopCatalogService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } },
        };
    }
}
