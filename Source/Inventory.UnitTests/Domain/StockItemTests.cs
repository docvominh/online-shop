using Inventory.Api.Domain;

using Shouldly;

namespace Inventory.UnitTests.Domain;

[TestClass]
public sealed class StockItemTests
{
    [TestMethod]
    public void Reserve_ShouldReduceAvailable_NotOnHand()
    {
        // Arrange
        var item = new StockItem(Guid.NewGuid(), 5);

        // Act
        item.Reserve(2);

        // Assert
        item.OnHand.ShouldBe(5);
        item.Reserved.ShouldBe(2);
        item.Available.ShouldBe(3);
    }

    [TestMethod]
    [DataRow(6)]
    [DataRow(0)]
    [DataRow(-1)]
    public void Reserve_ShouldReject_QuantityNotAvailable(int quantity)
    {
        // Arrange
        var item = new StockItem(Guid.NewGuid(), 5);

        // Act
        var reserve = () => item.Reserve(quantity);

        // Assert
        reserve.ShouldThrow<InvalidOperationException>();
        item.Reserved.ShouldBe(0);
    }

    [TestMethod]
    public void Commit_ShouldRemoveReservedUnitsFromStock()
    {
        // Arrange
        var item = new StockItem(Guid.NewGuid(), 5);
        item.Reserve(2);

        // Act
        item.Commit(2);

        // Assert
        item.OnHand.ShouldBe(3);
        item.Reserved.ShouldBe(0);
    }

    [TestMethod]
    public void Release_ShouldMakeReservedUnitsAvailableAgain()
    {
        // Arrange
        var item = new StockItem(Guid.NewGuid(), 5);
        item.Reserve(2);

        // Act
        item.Release(2);

        // Assert
        item.OnHand.ShouldBe(5);
        item.Available.ShouldBe(5);
    }

    [TestMethod]
    public void SetOnHand_ShouldReject_ValueBelowReserved()
    {
        // Arrange
        var item = new StockItem(Guid.NewGuid(), 5);
        item.Reserve(3);

        // Act
        var set = () => item.SetOnHand(2);

        // Assert
        set.ShouldThrow<InvalidOperationException>();
        item.OnHand.ShouldBe(5);
    }

    [TestMethod]
    public void Constructor_ShouldReject_NegativeStock()
    {
        // Arrange
        var productId = Guid.NewGuid();

        // Act
        var create = () => new StockItem(productId, -1);

        // Assert
        create.ShouldThrow<ArgumentOutOfRangeException>();
    }
}
