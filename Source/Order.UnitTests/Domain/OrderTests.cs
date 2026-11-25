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

    private static readonly DateTime Now = new (2026, 3, 1, 0, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    public void Ship_ShouldRecordTrackingNumber_AndReportFirstShipment()
    {
        // Arrange
        var order = NewOrder();

        // Act
        var first = order.Ship(" 33ABC ", Now);

        // Assert
        first.ShouldBeTrue();
        order.TrackingNumber.ShouldBe("33ABC");
        order.ShippedOn.ShouldBe(Now);
    }

    [TestMethod]
    public void Ship_ShouldOnlyCorrectTrackingNumber_WhenAlreadyShipped()
    {
        // Arrange
        var order = NewOrder();
        order.Ship("33ABC", Now);

        // Act
        var first = order.Ship("33XYZ", Now.AddDays(1));

        // Assert
        first.ShouldBeFalse();
        order.TrackingNumber.ShouldBe("33XYZ");
        order.ShippedOn.ShouldBe(Now);
    }

    [TestMethod]
    [DataRow("")]
    [DataRow("  ")]
    public void Ship_ShouldReject_BlankTrackingNumber(string trackingNumber)
    {
        // Arrange
        var order = NewOrder();

        // Act
        Action ship = () => order.Ship(trackingNumber, Now);

        // Assert
        ship.ShouldThrow<ArgumentException>();
        order.ShippedOn.ShouldBeNull();
    }

    [TestMethod]
    public void Ship_ShouldReject_CompletedOrder()
    {
        // Arrange
        var order = NewOrder();
        order.Ship("33ABC", Now);
        order.Complete(Now);

        // Act
        Action ship = () => order.Ship("33XYZ", Now);

        // Assert
        ship.ShouldThrow<InvalidOperationException>();
        order.TrackingNumber.ShouldBe("33ABC");
    }

    [TestMethod]
    public void Complete_ShouldRecordDate_ForShippedOrder()
    {
        // Arrange
        var order = NewOrder();
        order.Ship("33ABC", Now);

        // Act
        order.Complete(Now.AddDays(3));

        // Assert
        order.CompletedOn.ShouldBe(Now.AddDays(3));
    }

    [TestMethod]
    public void Complete_ShouldReject_OrderNotShipped()
    {
        // Arrange
        var order = NewOrder();

        // Act
        var complete = () => order.Complete(Now);

        // Assert
        complete.ShouldThrow<InvalidOperationException>();
        order.CompletedOn.ShouldBeNull();
    }

    [TestMethod]
    public void ChangeShippingAddress_ShouldReplaceCustomer_BeforeShipping()
    {
        // Arrange
        var order = NewOrder();
        var moved = Address(postCode: "3000").ToDomain();

        // Act
        order.ChangeShippingAddress(moved);

        // Assert
        order.Customer.ShouldBe(moved);
    }

    [TestMethod]
    public void ChangeShippingAddress_ShouldReject_ShippedOrder()
    {
        // Arrange
        var order = NewOrder();
        order.Ship("33ABC", Now);

        // Act
        var change = () => order.ChangeShippingAddress(Address(postCode: "3000").ToDomain());

        // Assert
        change.ShouldThrow<InvalidOperationException>();
        order.Customer.PostCode.ShouldBe("3034");
    }

    [TestMethod]
    public void Delete_ShouldHideOrder()
    {
        // Arrange
        var order = NewOrder();

        // Act
        order.Delete();

        // Assert
        order.Deleted.ShouldBeTrue();
    }

    [TestMethod]
    public void Restore_ShouldShowADeletedOrderAgain()
    {
        // Arrange
        var order = NewOrder();
        order.Delete();

        // Act
        order.Restore();

        // Assert
        order.Deleted.ShouldBeFalse();
    }
}
