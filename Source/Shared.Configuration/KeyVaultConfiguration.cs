using Azure.Extensions.AspNetCore.Configuration.Secrets;
using Azure.Identity;
using Azure.Security.KeyVault.Secrets;

using Microsoft.Extensions.Configuration;

namespace Shared.Configuration;

public static class KeyVaultConfiguration
{
    public const string UriSetting = "KeyVault:Uri";

    // Adds the vault's secrets when KeyVault:Uri is set (prod: the KeyVault__Uri environment variable); local
    // development leaves it unset and keeps appsettings.Local.json. Secrets are named <Service>--<config key>
    // (Source/infrastructure/README.md): Shared--* go to every service, then the service's own, which win. The service
    // is the first part of the application name, so Order.Api and Order.Database both read Order--*.
    // Added last, the vault overrides appsettings and environment variables. Signs in with DefaultAzureCredential
    // (workload identity in Kubernetes).
    public static ConfigurationManager AddKeyVaultSecrets(this ConfigurationManager configuration, string applicationName)
    {
        var uri = configuration[UriSetting];
        if (string.IsNullOrWhiteSpace(uri))
        {
            return configuration;
        }

        var client = new SecretClient(new Uri(uri), new DefaultAzureCredential());
        foreach (var prefix in new[] { "Shared", applicationName.Split('.')[0] })
        {
            configuration.AddAzureKeyVault(client, new AzureKeyVaultConfigurationOptions { Manager = new PrefixSecretManager(prefix) });
        }

        return configuration;
    }
}

// Loads only the secrets named <prefix>--*, as config keys without the prefix: Order--ConnectionStrings--Database
// becomes ConnectionStrings:Database.
public sealed class PrefixSecretManager(string prefix) : KeyVaultSecretManager
{
    private readonly string start = prefix + "--";

    // Key Vault names ignore case.
    public override bool Load(SecretProperties secret) => secret.Name.StartsWith(start, StringComparison.OrdinalIgnoreCase);

    public override string GetKey(KeyVaultSecret secret) => secret.Name[start.Length..].Replace("--", ConfigurationPath.KeyDelimiter);
}
