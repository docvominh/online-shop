using Azure.Identity;
using Azure.Security.KeyVault.Keys.Cryptography;

using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Shared.Encryption;

public static class EncryptionExtensions
{
    // Unwraps the keys in Encryption (EncryptionOptions) through Key Vault, signed in with DefaultAzureCredential (your
    // `az login` locally, the workload identity in Kubernetes), and registers FieldEncryptor and BlindIndex. Throws
    // when the keys can't be loaded, so the service doesn't start without them.
    public static async Task AddFieldEncryptionAsync(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection(EncryptionOptions.Section).Get<EncryptionOptions>() ?? new EncryptionOptions();
        var credential = new DefaultAzureCredential();
        var keys = await DataKeyRing.UnwrapAsync(options, keyId => new CryptographyClient(keyId, credential));

        services.AddSingleton(keys);
        services.AddSingleton<FieldEncryptor>();
        services.AddSingleton<BlindIndex>();
    }

    // Stores the property encrypted (FieldEncryptor). Its purpose is "<class>.<property>", e.g. "ShippingAddress.Email",
    // and is part of every stored value: renaming that class or property makes existing values undecryptable.
    // Never filter on the property in a query: equal values are stored differently. Use a BlindIndex column instead.
    public static PropertyBuilder<string> IsEncrypted(this PropertyBuilder<string> property, FieldEncryptor encryptor)
    {
        var purpose = $"{property.Metadata.DeclaringType.ClrType.Name}.{property.Metadata.Name}";

        return property.HasConversion(
            new ValueConverter<string, string>(plain => encryptor.Encrypt(plain, purpose), stored => encryptor.Decrypt(stored, purpose))
        );
    }
}
