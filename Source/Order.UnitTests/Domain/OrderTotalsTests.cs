using Order.Api.Domain;

using Shouldly;

namespace Order.UnitTests.Domain;

[TestClass]
public sealed class OrderTotalsTests
{
    [TestMethod]
    public void Calculate_ShouldAddGstAndStandardShipping()
    {
        // Arrange
        PricedLine[] lines = [new (25m, 2, false), new (12.5m, 1, false)];

        // Act
        var totals = OrderTotals.Calculate(lines);

        // Assert
        totals.Subtotal.ShouldBe(62.5m);
        totals.GstTax.ShouldBe(6.25m);
        totals.ShippingFee.ShouldBe(14m);
        totals.Total.ShouldBe(82.75m);
    }

    [TestMethod]
    public void Calculate_ShouldChargeLargeItemShipping_WhenAnyLineIsLarge()
    {
        // Arrange
        PricedLine[] lines = [new (25m, 1, false), new (40m, 1, true)];

        // Act
        var totals = OrderTotals.Calculate(lines);

        // Assert
        totals.ShippingFee.ShouldBe(20m);
    }

    [TestMethod]
    [DataRow(300.01, 0)]
    [DataRow(300, 20)]
    public void Calculate_ShouldShipFree_OnlyAboveThreshold(double subtotal, double expectedFee)
    {
        // Arrange
        PricedLine[] lines = [new ((decimal)subtotal, 1, true)];

        // Act
        var totals = OrderTotals.Calculate(lines);

        // Assert
        totals.ShippingFee.ShouldBe((decimal)expectedFee);
    }

    [TestMethod]
    public void Calculate_ShouldRoundGstToTheCent()
    {
        // Arrange
        PricedLine[] lines = [new (13.75m, 1, false)];

        // Act
        var totals = OrderTotals.Calculate(lines);

        // Assert
        totals.GstTax.ShouldBe(1.38m);
        totals.Total.ShouldBe(29.13m);
    }

    [TestMethod]
    public void Calculate_ShouldBeZero_ForEmptyCart()
    {
        // Arrange
        PricedLine[] lines = [];

        // Act
        var totals = OrderTotals.Calculate(lines);

        // Assert
        totals.Total.ShouldBe(0m);
    }
}
