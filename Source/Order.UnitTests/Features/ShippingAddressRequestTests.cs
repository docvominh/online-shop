using System.ComponentModel.DataAnnotations;

using Order.Api.Features.Orders;

using Shouldly;

using static Order.UnitTests.TestData;

namespace Order.UnitTests.Features;

[TestClass]
public sealed class ShippingAddressRequestTests
{
    [TestMethod]
    [DataRow("AU", "VIC", "3034")]
    [DataRow("AU", "NT", "0800")]
    [DataRow("NZ", "AUK", "1010")]
    [DataRow("US", "NY", "10001-1234")]
    public void Validate_ShouldAccept_AddressOfAShippingCountry(string country, string state, string postCode)
    {
        // Arrange
        var address = Address(country, state, postCode);

        // Act
        var errors = Validate(address);

        // Assert
        errors.ShouldBeEmpty();
    }

    [TestMethod]
    [DataRow("FR", "VIC", "3034", nameof(ShippingAddressRequest.Country))]
    [DataRow("AU", "NY", "3034", nameof(ShippingAddressRequest.State))]
    [DataRow("AU", "VIC", "303", nameof(ShippingAddressRequest.PostCode))]
    [DataRow("US", "NY", "1000", nameof(ShippingAddressRequest.PostCode))]
    public void Validate_ShouldReject_FieldThatDoesNotFitTheCountry(string country, string state, string postCode, string field)
    {
        // Arrange
        var address = Address(country, state, postCode);

        // Act
        var errors = Validate(address);

        // Assert
        errors.ShouldHaveSingleItem().MemberNames.ShouldBe([field]);
    }

    [TestMethod]
    public void Validate_ShouldReject_MissingFieldsAndBadPhoneOrEmail()
    {
        // Arrange
        var address = Address(email: "not-an-email") with { FirstName = null, Phone = "04-81" };

        // Act
        var errors = Validate(address);

        // Assert
        errors.SelectMany(e => e.MemberNames).ShouldBe(["FirstName", "Phone", "Email"], ignoreOrder: true);
    }

    private static List<ValidationResult> Validate(ShippingAddressRequest address)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(address, new ValidationContext(address), results, validateAllProperties: true);

        return results;
    }
}
