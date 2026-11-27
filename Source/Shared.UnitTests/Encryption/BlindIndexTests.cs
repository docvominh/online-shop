using Shared.Encryption;

using Shouldly;

using static Shared.UnitTests.Encryption.FieldEncryptorTests;

namespace Shared.UnitTests.Encryption;

[TestClass]
public sealed class BlindIndexTests
{
    private readonly BlindIndex sut = new (Ring(Key(7)));

    [TestMethod]
    public void Email_ShouldIgnoreCaseAndSurroundingSpaces()
    {
        // Arrange
        const string typed = " Ann@Shop.TEST ";

        // Act
        var hash = sut.Email(typed);

        // Assert
        hash.ShouldBe(sut.Email("ann@shop.test"));
        hash.ShouldNotBe(sut.Email("bob@shop.test"));
    }

    [TestMethod]
    public void Phone_ShouldCompareDigitsOnly()
    {
        // Arrange
        const string typed = "(481) 815-959";

        // Act
        var hash = sut.Phone(typed);

        // Assert
        hash.ShouldBe(sut.Phone("481815959"));
        hash.ShouldNotBe(sut.Phone("481815958"));
    }

    [TestMethod]
    public void Name_ShouldIgnoreCaseAndExtraSpaces()
    {
        // Arrange
        const string typed = "  ann   LEE ";

        // Act
        var hash = sut.Name(typed);

        // Assert
        hash.ShouldBe(sut.Name("Ann Lee"));
        hash.ShouldNotBe(sut.Name("Ann"));
    }

    [TestMethod]
    public void Hash_ShouldDifferByKind_AndByIndexKey()
    {
        // Arrange
        var otherKey = new BlindIndex(Ring(Key(8)));

        // Act
        var email = sut.Email("ann");
        var name = sut.Name("ann");

        // Assert
        email.ShouldNotBe(name);
        otherKey.Email("ann").ShouldNotBe(email);
    }

    private static DataKeyRing Ring(byte[] indexKey) => new ("v1", new Dictionary<string, byte[]> { ["v1"] = Key(1) }, indexKey);
}
