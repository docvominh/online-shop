using System.Security.Cryptography;
using System.Text;

namespace Shared.Encryption;

// Encrypts one column value with AES-256-GCM: "enc:<version>:<base64(nonce | ciphertext | tag)>".
// The nonce is random, so equal values look different.
// The purpose (e.g. "ShippingAddress.Email") is authenticated with the value, so a value
// copied into another column fails to decrypt instead of showing up there.
public sealed class FieldEncryptor(DataKeyRing keys)
{
    private const string Prefix = "enc:";
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public string Encrypt(string plain, string purpose)
    {
        var data = Encoding.UTF8.GetBytes(plain);
        var output = new byte[NonceSize + data.Length + TagSize];
        var nonce = output.AsSpan(0, NonceSize);
        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(keys.Active, TagSize);
        aes.Encrypt(nonce, data, output.AsSpan(NonceSize, data.Length), output.AsSpan(NonceSize + data.Length), Encoding.UTF8.GetBytes(purpose));

        return $"{Prefix}{keys.ActiveVersion}:{Convert.ToBase64String(output)}";
    }

    // Throws CryptographicException for a value that isn't ours, was changed, or belongs to another purpose.
    // The message never includes the value.
    public string Decrypt(string stored, string purpose)
    {
        var separator = stored.StartsWith(Prefix, StringComparison.Ordinal) ? stored.IndexOf(':', Prefix.Length) : -1;
        if (separator < 0)
        {
            throw new CryptographicException($"{purpose} isn't encrypted.");
        }

        var version = stored[Prefix.Length..separator];
        if (!keys.TryGet(version, out var key))
        {
            throw new CryptographicException($"{purpose} is encrypted with unknown key version '{version}'.");
        }

        var input = Convert.FromBase64String(stored[(separator + 1)..]);
        if (input.Length < NonceSize + TagSize)
        {
            throw new CryptographicException($"{purpose} is too short to be encrypted.");
        }

        var plain = new byte[input.Length - NonceSize - TagSize];
        using var aes = new AesGcm(key, TagSize);
        aes.Decrypt(
            input.AsSpan(0, NonceSize),
            input.AsSpan(NonceSize, plain.Length),
            input.AsSpan(NonceSize + plain.Length),
            plain,
            Encoding.UTF8.GetBytes(purpose)
        );

        return Encoding.UTF8.GetString(plain);
    }
}
