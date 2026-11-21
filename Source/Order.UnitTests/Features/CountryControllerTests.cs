using Order.Api.Features.Countries;

using Shouldly;

namespace Order.UnitTests.Features;

[TestClass]
public sealed class CountryControllerTests
{
    [TestMethod]
    public void Get_ShouldList_ShippingCountriesWithStates()
    {
        // Arrange
        var sut = new CountryController();

        // Act
        var countries = sut.Get();

        // Assert
        countries.Select(c => c.Code).ShouldBe(["AU", "NZ", "US"]);
        var australia = countries[0];
        australia.PhonePrefix.ShouldBe("+61");
        australia.States.ShouldContain(new StateOption("VIC", "Victoria"));
        australia.States.Count.ShouldBe(8);
    }

    [TestMethod]
    public void Get_ShouldNotList_CountriesTheShopDoesNotShipTo()
    {
        // Arrange
        var sut = new CountryController();

        // Act
        var countries = sut.Get();

        // Assert
        countries.ShouldNotContain(c => c.Code == "FR");
    }
}
