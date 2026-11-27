namespace Shared.Encryption;

// The "Encryption" section, written by `scripts/shop keys new`. Each key is stored wrapped by a Key Vault key (KEK), so
// the section is useless without access to that vault. See docs/EncryptAtRest.md.
public sealed class EncryptionOptions
{
    public const string Section = "Encryption";

    // The data key new values are encrypted with. Older versions stay in Keys so their values still decrypt.
    public string ActiveVersion { get; init; } = "";

    public Dictionary<string, WrappedKeyOptions> Keys { get; init; } = [];

    // For the blind index (BlindIndex); never the same as a data key.
    public WrappedKeyOptions? IndexKey { get; init; }
}

public sealed class WrappedKeyOptions
{
    // The KEK with its version, e.g. https://online-shop-kv-local.vault.azure.net/keys/order-pii-kek/<version>.
    public string KeyId { get; init; } = "";

    // The 32-byte key wrapped with RSA-OAEP-256, base64url as Key Vault returns it.
    public string WrappedKey { get; init; } = "";
}
