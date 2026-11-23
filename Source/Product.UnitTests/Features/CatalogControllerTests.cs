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

    // A guest has no identity; a signed-in user carries roles in the `roles` claim (see AddAccessTokens).
    private CatalogController Controller(string? role)
    {
        var identity = role is null ? new ClaimsIdentity() : new ClaimsIdentity([new Claim("roles", role)], "Bearer", "name", "roles");

        return new CatalogController(catalogService.Object)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(identity) } },
        };
    }
}
