using System.Buffers.Text;

using Azure.Security.KeyVault.Keys;
using Azure.Security.KeyVault.Keys.Cryptography;

using Moq;

using Shared.Encryption;

using Shouldly;

using static Shared.UnitTests.Encryption.FieldEncryptorTests;

namespace Shared.UnitTests.Encryption;

[TestClass]
public sealed class DataKeyRingTests
{
    private const string KekId = "https://kv.vault.azure.net/keys/order-pii-kek/abc";
    private readonly Mock<CryptographyClient> client = new ();

    [TestMethod]
    public async Task UnwrapAsync_ShouldUnwrapEveryKey_WithItsKek()
    {
        // Arrange
        Unwraps("wrapped-v1", Key(1));
        Unwraps("wrapped-index", Key(2));
        var options = Options(("v1", Wrapped("wrapped-v1")), Wrapped("wrapped-index"));
        var keyIds = new List<Uri>();

        // Act
        var ring = await DataKeyRing.UnwrapAsync(options, keyId => { keyIds.Add(keyId); return client.Object; });

        // Assert
        ring.ActiveVersion.ShouldBe("v1");
        ring.Active.ShouldBe(Key(1));
        ring.IndexKey.ShouldBe(Key(2));
        keyIds.ShouldAllBe(id => id == new Uri(KekId));
    }

    [TestMethod]
    public async Task UnwrapAsync_ShouldThrow_WhenTheKeysAreNotSet()
    {
        // Arrange
        var options = new EncryptionOptions();

        // Act
        var act = () => DataKeyRing.UnwrapAsync(options, _ => client.Object);

        // Assert
        (await act.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldContain("shop keys new");
    }

    [TestMethod]
    public async Task UnwrapAsync_ShouldThrow_WhenAWrappedKeyIsEmpty()
    {
        // Arrange
        var options = Options(("v1", new WrappedKeyOptions { KeyId = KekId, WrappedKey = "" }), Wrapped("wrapped-index"));

        // Act
        var act = () => DataKeyRing.UnwrapAsync(options, _ => client.Object);

        // Assert
        (await act.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldContain("Encryption:Keys:v1:WrappedKey");
    }

    [TestMethod]
    public async Task UnwrapAsync_ShouldThrow_WhenAKeyIsNot32Bytes()
    {
        // Arrange
        Unwraps("wrapped-v1", new byte[31]);
        Unwraps("wrapped-index", Key(2));
        var options = Options(("v1", Wrapped("wrapped-v1")), Wrapped("wrapped-index"));

        // Act
        var act = () => DataKeyRing.UnwrapAsync(options, _ => client.Object);

        // Assert
        (await act.ShouldThrowAsync<InvalidOperationException>()).Message.ShouldContain("not 31");
    }

    [TestMethod]
    public void Constructor_ShouldThrow_WhenTheActiveVersionIsMissing()
    {
        // Arrange
        var keys = new Dictionary<string, byte[]> { ["v1"] = Key(1) };

        // Act
        var act = () => new DataKeyRing("v2", keys, Key(2));

        // Assert
        act.ShouldThrow<InvalidOperationException>().Message.ShouldContain("'v2'");
    }

    [TestMethod]
    public void Constructor_ShouldThrow_ForAVersionWithASeparator()
    {
        // Arrange
        var keys = new Dictionary<string, byte[]> { ["v:1"] = Key(1) };

        // Act
        var act = () => new DataKeyRing("v:1", keys, Key(2));

        // Assert
        act.ShouldThrow<InvalidOperationException>();
    }

    private void Unwraps(string wrapped, byte[] key) =>
        client.Setup(c => c.UnwrapKeyAsync(
                    KeyWrapAlgorithm.RsaOaep256,
                    It.Is<byte[]>(b => b.SequenceEqual(System.Text.Encoding.UTF8.GetBytes(wrapped))),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(CryptographyModelFactory.UnwrapResult(KekId, key, KeyWrapAlgorithm.RsaOaep256));

    private static WrappedKeyOptions Wrapped(string wrapped) =>
        new () { KeyId = KekId, WrappedKey = Base64Url.EncodeToString(System.Text.Encoding.UTF8.GetBytes(wrapped)) };

    private static EncryptionOptions Options((string Version, WrappedKeyOptions Key) key, WrappedKeyOptions indexKey) =>
        new () { ActiveVersion = key.Version, Keys = new () { [key.Version] = key.Key }, IndexKey = indexKey };
}
