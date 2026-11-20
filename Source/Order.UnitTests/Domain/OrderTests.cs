using Order.Api.Domain;

using Shouldly;

namespace Order.UnitTests.Domain;

[TestClass]
public sealed class OrderTests
{
    [TestMethod]
    public void Constructor_ShouldTotalAllLines()
    {
        // Arrange
        OrderLine[] lines = [new (Guid.NewGuid(), "Cable", 25m, 2), new (Guid.NewGuid(), "Switch", 12.5m, 1)];

        // Act
        var order = new Api.Domain.Order(Guid.NewGuid(), "a@shop.test", lines);

        // Assert
        order.Total.ShouldBe(62.5m);
        order.Lines.Count.ShouldBe(2);
    }

    [TestMethod]
    public void Constructor_ShouldReject_OrderWithoutLines()
    {
        // Arrange
        OrderLine[] lines = [];

        // Act
        var create = () => new Api.Domain.Order(Guid.NewGuid(), "a@shop.test", lines);

        // Assert
        create.ShouldThrow<ArgumentException>();
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void OrderLine_ShouldReject_QuantityBelowOne(int quantity)
    {
        // Arrange
        var productId = Guid.NewGuid();

        // Act
        var create = () => new OrderLine(productId, "Cable", 25m, quantity);

        // Assert
        create.ShouldThrow<ArgumentOutOfRangeException>();
    }
}
