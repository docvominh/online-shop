using System.Reflection;

using Microsoft.AspNetCore.Authorization;

using Product.Api.Features.Catalog;
using Product.Api.Features.Files;
using Product.Api.Features.Manage;

using Shared.Web;

using Shouldly;

namespace Product.UnitTests.Features;

[TestClass]
public sealed class AuthorizationTests
{
    [TestMethod]
    [DataRow(typeof(ManagerProductController))]
    [DataRow(typeof(ManagerTagController))]
    [DataRow(typeof(ManagerFileController))]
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
    public void CatalogController_ShouldBeOpenToGuests()
    {
        // Arrange
        var controller = typeof(CatalogController);

        // Act
        var authorize = controller.GetCustomAttribute<AuthorizeAttribute>();

        // Assert
        authorize.ShouldBeNull();
    }
}
