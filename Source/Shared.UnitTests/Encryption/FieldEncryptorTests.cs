using System.Security.Cryptography;

using Shared.Encryption;

using Shouldly;

namespace Shared.UnitTests.Encryption;

[TestClass]
public sealed class FieldEncryptorTests
{
    private const string Purpose = "ShippingAddress.Email";
    private static readonly byte[] V1 = Key(1);
    private static readonly byte[] V2 = Key(2);
    private readonly FieldEncryptor sut = new (Ring("v1", ("v1", V1)));

    [TestMethod]
    [DataRow("ann@shop.test")]
    [DataRow("")]
    [DataRow("Nguyễn Văn Ánh, 1 Main St")]
    public void Decrypt_ShouldReturnTheOriginal(string plain)
    {
        // Arrange
        var stored = sut.Encrypt(plain, Purpose);

        // Act
        var result = sut.Decrypt(stored, Purpose);

        // Assert
        stored.ShouldStartWith("enc:v1:");
        stored.ShouldNotContain(plain == "" ? "\0" : plain);
        result.ShouldBe(plain);
    }

    [TestMethod]
    public void Encrypt_ShouldStoreEqualValuesDifferently()
    {
        // Arrange
        const string plain = "ann@shop.test";

        // Act
        var first = sut.Encrypt(plain, Purpose);
        var second = sut.Encrypt(plain, Purpose);

        // Assert
        first.ShouldNotBe(second);
    }

    [TestMethod]
    public void Decrypt_ShouldReadOlderVersions_AfterTheActiveVersionChanges()
    {
        // Arrange
        var stored = sut.Encrypt("ann@shop.test", Purpose);
        var rotated = new FieldEncryptor(Ring("v2", ("v1", V1), ("v2", V2)));

        // Act
        var result = rotated.Decrypt(stored, Purpose);

        // Assert
        result.ShouldBe("ann@shop.test");
        rotated.Encrypt("x", Purpose).ShouldStartWith("enc:v2:");
    }

    [TestMethod]
    public void Decrypt_ShouldThrow_WhenTheValueWasChanged()
    {
        // Arrange
        var stored = sut.Encrypt("ann@shop.test", Purpose);
        var bytes = Convert.FromBase64String(stored["enc:v1:".Length..]);
        bytes[^1] ^= 1;
        var tampered = "enc:v1:" + Convert.ToBase64String(bytes);

        // Act
        var act = () => sut.Decrypt(tampered, Purpose);

        // Assert
        act.ShouldThrow<CryptographicException>();
    }

    [TestMethod]
    public void Decrypt_ShouldThrow_ForAnotherPurpose()
    {
        // Arrange
        var stored = sut.Encrypt("Ann", "ShippingAddress.FirstName");

        // Act
        var act = () => sut.Decrypt(stored, Purpose);

        // Assert
        act.ShouldThrow<CryptographicException>();
    }

    [TestMethod]
    public void Decrypt_ShouldThrow_ForAnUnknownVersion()
    {
        // Arrange
        var stored = new FieldEncryptor(Ring("v9", ("v9", V2))).Encrypt("ann@shop.test", Purpose);

        // Act
        var act = () => sut.Decrypt(stored, Purpose);

        // Assert
        act.ShouldThrow<CryptographicException>().Message.ShouldContain("'v9'");
    }

    [TestMethod]
    [DataRow("ann@shop.test")]
    [DataRow("enc:v1")]
    [DataRow("enc:v1:AAAA")]
    public void Decrypt_ShouldThrow_WithoutRevealingTheValue_WhenItIsNotEncrypted(string stored)
    {
        // Arrange
        var act = () => sut.Decrypt(stored, Purpose);

        // Act
        var exception = act.ShouldThrow<CryptographicException>();

        // Assert
        exception.Message.ShouldNotContain("ann@shop.test");
    }

    internal static byte[] Key(byte fill) => Enumerable.Repeat(fill, DataKeyRing.KeySize).ToArray();

    private static DataKeyRing Ring(string active, params (string Version, byte[] Key)[] keys) =>
        new (active, keys.ToDictionary(k => k.Version, k => k.Key), Key(9));
}
