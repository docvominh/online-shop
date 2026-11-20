using System.Security.Cryptography;

using Microsoft.IdentityModel.Tokens;

namespace Identity.Api.Features.Keys;

// The RSA key that signs access tokens. Only this service holds the private part; the others validate with the public
// part from /.well-known/jwks.json, so they can't create tokens.
public sealed class SigningKey
{
    public SigningKey(RSA rsa)
    {
        var key = new RsaSecurityKey(rsa);
        key.KeyId = Base64UrlEncoder.Encode(key.ComputeJwkThumbprint());
        Credentials = new SigningCredentials(key, SecurityAlgorithms.RsaSha256);

        var publicKey = JsonWebKeyConverter.ConvertFromRSASecurityKey(new RsaSecurityKey(rsa.ExportParameters(false)) { KeyId = key.KeyId });
        PublicKey = new Jwk(publicKey.Kty, "sig", SecurityAlgorithms.RsaSha256, key.KeyId, publicKey.N, publicKey.E);
        ValidationKey = key;
    }

    public SigningCredentials Credentials { get; }

    public SecurityKey ValidationKey { get; }

    public Jwk PublicKey { get; }

    // Jwt:SigningKey holds a PEM private key (user secrets, Key Vault). Development may leave it out: a key is created once
    // and kept in the user's local app data, outside the repo. A new key at every start would make the other services
    // reject tokens for up to 5 minutes, until they fetch the keys again.
    public static SigningKey Load(IConfiguration configuration, IHostEnvironment environment)
    {
        var pem = configuration["Jwt:SigningKey"];

        if (string.IsNullOrWhiteSpace(pem))
        {
            if (!environment.IsDevelopment())
            {
                throw new InvalidOperationException("Jwt:SigningKey is missing. Set an RSA private key in PEM format.");
            }

            pem = DevelopmentKey(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "online-shop", "identity-signing-key.pem"));
        }

        var rsa = RSA.Create();
        rsa.ImportFromPem(pem);

        return new SigningKey(rsa);
    }

    internal static string DevelopmentKey(string path)
    {
        if (!File.Exists(path))
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, RSA.Create(2048).ExportPkcs8PrivateKeyPem());

            if (!OperatingSystem.IsWindows())
            {
                File.SetUnixFileMode(path, UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }

        return File.ReadAllText(path);
    }
}

public sealed record Jwk(string Kty, string Use, string Alg, string Kid, string N, string E);
