using System.Security.Cryptography;
using System.Text;

namespace Shared.Encryption;

// Keyed hashes of normalized values, stored next to encrypted columns so they can still be found by exact match.
// Equal values give equal hashes; without the index key the hash says nothing about the value.
public sealed class BlindIndex(DataKeyRing keys)
{
    // Trimmed and lower-case.
    public string Email(string email) => Hash("email", email.Trim().ToLowerInvariant());

    // Digits only, so "481 815 959" and "481815959" match.
    public string Phone(string phone) => Hash("phone", string.Concat(phone.Where(char.IsAsciiDigit)));

    // "First Last" lower-case, with extra spaces removed.
    public string Name(string fullName) =>
        Hash("name", string.Join(' ', fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)).ToLowerInvariant());

    // The kind is hashed too, so an email and a name with the same text don't match.
    private string Hash(string kind, string value) => Convert.ToBase64String(HMACSHA256.HashData(keys.IndexKey, Encoding.UTF8.GetBytes($"{kind}:{value}")));
}
