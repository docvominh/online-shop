using Order.Api;
using Order.Api.Domain;
using Order.Api.Saga;

using Shouldly;

using static Order.UnitTests.TestData;

namespace Order.UnitTests;

[TestClass]
public sealed class OrderDbContextTests
{
    [TestMethod]
    [DataRow(typeof(ShippingAddress), nameof(ShippingAddress.FirstName))]
    [DataRow(typeof(ShippingAddress), nameof(ShippingAddress.LastName))]
    [DataRow(typeof(ShippingAddress), nameof(ShippingAddress.Phone))]
    [DataRow(typeof(ShippingAddress), nameof(ShippingAddress.Email))]
    [DataRow(typeof(ShippingAddress), nameof(ShippingAddress.Address))]
    [DataRow(typeof(OrderState), nameof(OrderState.CustomerEmail))]
    public void Model_ShouldEncrypt_CustomerDetails(Type type, string property)
    {
        // Arrange
        using var db = NewDb();

        // Act
        var converter = db.Model.FindEntityType(type)!.FindProperty(property)!.GetValueConverter();

        // Assert
        converter.ShouldNotBeNull();
        var stored = (string)converter.ConvertToProvider("Ann")!;
        stored.ShouldStartWith("enc:v1:");
        converter.ConvertFromProvider(stored).ShouldBe("Ann");
    }

    [TestMethod]
    [DataRow(nameof(ShippingAddress.Location))]
    [DataRow(nameof(ShippingAddress.State))]
    [DataRow(nameof(ShippingAddress.PostCode))]
    public void Model_ShouldKeepSearchableAddressPartsPlain(string property)
    {
        // Arrange
        using var db = NewDb();

        // Act
        var converter = db.Model.FindEntityType(typeof(ShippingAddress))!.FindProperty(property)!.GetValueConverter();

        // Assert
        converter.ShouldBeNull();
    }

    [TestMethod]
    public async Task SaveChangesAsync_ShouldSetTheSearchHashes_OfANewOrder()
    {
        // Arrange
        await using var db = NewDb();
        var order = NewOrder();
        db.Orders.Add(order);

        // Act
        await db.SaveChangesAsync();

        // Assert
        var customer = db.Entry(order.Customer);
        customer.Property(OrderDbContext.EmailHash).CurrentValue.ShouldBe(SearchIndex.Email("a@shop.test"));
        customer.Property(OrderDbContext.PhoneHash).CurrentValue.ShouldBe(SearchIndex.Phone("481 815 959"));
        customer.Property(OrderDbContext.NameHash).CurrentValue.ShouldBe(SearchIndex.Name("Ann Lee"));
    }

    [TestMethod]
    public void SaveChanges_ShouldUpdateTheSearchHashes_WhenTheAddressChanges()
    {
        // Arrange
        using var db = NewDb();
        var order = NewOrder();
        db.Orders.Add(order);
        db.SaveChanges();

        // Act
        order.ChangeShippingAddress(Address(email: "new@shop.test").ToDomain());
        db.SaveChanges();

        // Assert
        db.Entry(order.Customer).Property(OrderDbContext.EmailHash).CurrentValue.ShouldBe(SearchIndex.Email("new@shop.test"));
    }
}
