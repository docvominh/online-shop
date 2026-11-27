using System.Buffers.Text;

using Azure.Security.KeyVault.Keys.Cryptography;

namespace Shared.Encryption;

// The plain data keys and index key, unwrapped once at startup and kept in memory only.
public sealed class DataKeyRing
{
    public const int KeySize = 32;

    private readonly IReadOnlyDictionary<string, byte[]> keys;

    public DataKeyRing(string activeVersion, IReadOnlyDictionary<string, byte[]> keys, byte[] indexKey)
    {
        if (!keys.ContainsKey(activeVersion))
        {
            throw new InvalidOperationException($"Encryption:ActiveVersion '{activeVersion}' isn't in Encryption:Keys.");
        }

        foreach (var (version, key) in keys)
        {
            // The version is part of every stored value ("enc:v1:..."), so it can't contain the separator.
            if (version.Length == 0 || version.Contains(':'))
            {
                throw new InvalidOperationException($"Encryption key version '{version}' must be non-empty and contain no ':'.");
            }

            CheckSize(key, $"Encryption:Keys:{version}");
        }

        CheckSize(indexKey, "Encryption:IndexKey");
        ActiveVersion = activeVersion;
        this.keys = keys;
        IndexKey = indexKey;
    }

    public string ActiveVersion { get; }

    public byte[] Active => keys[ActiveVersion];

    public byte[] IndexKey { get; }

    public bool TryGet(string version, out byte[] key) => keys.TryGetValue(version, out key!);

    // Unwraps every configured key with its Key Vault KEK. Throws when a setting is missing or a key can't be unwrapped,
    // so the service stops at startup instead of failing on the first order.
    public static async Task<DataKeyRing> UnwrapAsync(
        EncryptionOptions options,
        Func<Uri, CryptographyClient> clientFor,
        CancellationToken cancellationToken = default
    )
    {
        if (options.Keys.Count == 0 || options.IndexKey is null)
        {
            throw new InvalidOperationException("Set Encryption:Keys and Encryption:IndexKey (run `scripts/shop keys new`).");
        }

        var keys = new Dictionary<string, byte[]>();
        foreach (var (version, wrapped) in options.Keys)
        {
            keys[version] = await UnwrapAsync(wrapped, $"Encryption:Keys:{version}", clientFor, cancellationToken);
        }

        var indexKey = await UnwrapAsync(options.IndexKey, "Encryption:IndexKey", clientFor, cancellationToken);

        return new DataKeyRing(options.ActiveVersion, keys, indexKey);
    }

    private static async Task<byte[]> UnwrapAsync(
        WrappedKeyOptions wrapped,
        string setting,
        Func<Uri, CryptographyClient> clientFor,
        CancellationToken cancellationToken
    )
    {
        if (!Uri.TryCreate(wrapped.KeyId, UriKind.Absolute, out var keyId) || string.IsNullOrWhiteSpace(wrapped.WrappedKey))
        {
            throw new InvalidOperationException($"Set {setting}:KeyId and {setting}:WrappedKey (run `scripts/shop keys new`).");
        }

        var result = await clientFor(keyId).UnwrapKeyAsync(KeyWrapAlgorithm.RsaOaep256, Base64Url.DecodeFromChars(wrapped.WrappedKey), cancellationToken);

        return result.Key;
    }

    private static void CheckSize(byte[] key, string setting)
    {
        if (key.Length != KeySize)
        {
            throw new InvalidOperationException($"{setting} must be {KeySize} bytes, not {key.Length}.");
        }
    }
}
