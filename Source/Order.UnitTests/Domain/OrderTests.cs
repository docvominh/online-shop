using Order.Api.Domain;

using Shouldly;

using static Order.UnitTests.TestData;

namespace Order.UnitTests.Domain;

[TestClass]
public sealed class OrderTests
{
    [TestMethod]
    public void Constructor_ShouldSetCustomerAndTotals()
    {
        // Arrange
        OrderLine[] lines = [new (NewProduct(Guid.NewGuid(), price: 25m), 2), new (NewProduct(Guid.NewGuid(), "Switch", 12.5m), 1)];
        var customer = Address().ToDomain();

        // Act
        var order = new Api.Domain.Order(Guid.NewGuid(), customer, lines);

        // Assert
        order.CustomerEmail.ShouldBe("a@shop.test");
        order.Customer.ShouldBe(customer);
        order.Subtotal.ShouldBe(62.5m);
        order.GstTax.ShouldBe(6.25m);
        order.ShippingFee.ShouldBe(14m);
        order.Total.ShouldBe(82.75m);
        order.Lines.Count.ShouldBe(2);
    }

    [TestMethod]
    public void Constructor_ShouldReject_OrderWithoutLines()
    {
        // Arrange
        OrderLine[] lines = [];

        // Act
        var create = () => new Api.Domain.Order(Guid.NewGuid(), Address().ToDomain(), lines);

        // Assert
        create.ShouldThrow<ArgumentException>();
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void OrderLine_ShouldReject_QuantityBelowOne(int quantity)
    {
        // Arrange
        var product = NewProduct(Guid.NewGuid());

        // Act
        var create = () => new OrderLine(product, quantity);

        // Assert
        create.ShouldThrow<ArgumentOutOfRangeException>();
    }

    [TestMethod]
    public void OrderLine_ShouldCopyProductAsItIsNow()
    {
        // Arrange
        var product = NewProduct(Guid.NewGuid(), "Fuse box", 80m, largeItem: true);

        // Act
        var line = new OrderLine(product, 3);
        product.Update("Fuse box v2", 90m, "fuse-box-v2", "https://img/new.png", false, true);

        // Assert
        line.Name.ShouldBe("Fuse box");
        line.UnitPrice.ShouldBe(80m);
        line.LargeItem.ShouldBeTrue();
        line.Subtotal.ShouldBe(240m);
    }

    [TestMethod]
    public void ShippingAddress_ShouldFormatForDisplay()
    {
        // Arrange
        var address = Address().ToDomain();

        // Act
        var (name, phone, formatted) = (address.FullName, address.FullPhone, address.Formatted);

        // Assert
        name.ShouldBe("Ann Lee");
        phone.ShouldBe("+61 481 815 959");
        formatted.ShouldBe("1 Main St, Avondale Heights, VIC 3034, Australia");
    }
}
