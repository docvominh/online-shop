using Product.Api.Domain;

using Shouldly;

using static Product.UnitTests.TestData;

namespace Product.UnitTests.Domain;

[TestClass]
public sealed class LaptopSpecTests
{
    private readonly Manufacturer apple = NewManufacturer();
    private Processor M3 => NewProcessor(apple);

    [TestMethod]
    public void Constructor_ShouldTrimModelName_AndDropBlankOrRepeatedColours()
    {
        // Arrange
        var details = Spec(apple, M3, colors: [" Midnight ", "", "Midnight", "Starlight"]) with { ModelName = " MacBook Air " };

        // Act
        var spec = new LaptopSpec(details);

        // Assert
        spec.ModelName.ShouldBe("MacBook Air");
        spec.Colors.ShouldBe(["Midnight", "Starlight"]);
        spec.RamMb.ShouldBe(8192);
    }

    [TestMethod]
    [DataRow(0, 1.24, 8, DisplayName = "No screen")]
    [DataRow(13.6, 0, 8, DisplayName = "No weight")]
    [DataRow(13.6, 1.24, 0, DisplayName = "No memory")]
    [DataRow(-1, 1.24, 8, DisplayName = "Negative screen")]
    public void Constructor_ShouldReject_SizesThatAreNotPositive(double screen, double weight, int ramGb)
    {
        // Arrange
        var details = Spec(apple, M3, screen: (decimal)screen, weight: (decimal)weight, ramGb: ramGb);

        // Act
        var act = () => new LaptopSpec(details);

        // Assert
        act.ShouldThrow<ArgumentException>();
    }

    [TestMethod]
    public void Constructor_ShouldReject_DiscontinuedBeforeRelease()
    {
        // Arrange
        var details = Spec(apple, M3, year: 2024, discontinued: new DateOnly(2023, 1, 1));

        // Act
        var act = () => new LaptopSpec(details);

        // Assert
        act.ShouldThrow<ArgumentException>().Message.ShouldContain("discontinued");
    }

    [TestMethod]
    public void Constructor_ShouldReject_NoColour()
    {
        // Arrange
        var details = Spec(apple, M3, colors: [" "]);

        // Act
        var act = () => new LaptopSpec(details);

        // Assert
        act.ShouldThrow<ArgumentException>().Message.ShouldContain("colour");
    }

    [TestMethod]
    public void Features_ShouldCombineAndSplit()
    {
        // Arrange
        LaptopFeatures[] features = [LaptopFeatures.TouchBar, LaptopFeatures.Retina, LaptopFeatures.TouchBar];

        // Act
        var combined = features.Combine();

        // Assert
        combined.ShouldBe(LaptopFeatures.Retina | LaptopFeatures.TouchBar);
        combined.Split().ShouldBe([LaptopFeatures.Retina, LaptopFeatures.TouchBar]);
        LaptopFeatures.None.Split().ShouldBeEmpty();
    }

    [TestMethod]
    public void Product_ShouldOwnASpec_OnlyWhenGivenOne()
    {
        // Arrange
        var laptop = new Api.Domain.Product(Guid.NewGuid(), Details(spec: Spec(apple, M3)), [NewTag()], "admin", Now);

        // Act
        laptop.Update(Details(), [NewTag()], "editor", Now.AddDays(1));

        // Assert
        laptop.Spec.ShouldBeNull();
    }
}
