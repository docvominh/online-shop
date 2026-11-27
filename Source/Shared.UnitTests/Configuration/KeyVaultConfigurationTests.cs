using Azure.Security.KeyVault.Secrets;

using Microsoft.Extensions.Configuration;

using Shared.Configuration;

using Shouldly;

namespace Shared.UnitTests.Configuration;

[TestClass]
public sealed class KeyVaultConfigurationTests
{
    private readonly PrefixSecretManager order = new ("Order");

    [TestMethod]
    [DataRow("Order--ConnectionStrings--Database")]
    [DataRow("order--Encryption--Keys--v1--WrappedKey")]
    public void Load_ShouldTakeTheServicesSecrets(string name)
    {
        // Arrange
        var secret = new SecretProperties(name);

        // Act
        var loaded = order.Load(secret);

        // Assert
        loaded.ShouldBeTrue();
    }

    [TestMethod]
    [DataRow("Payment--Stripe--SecretKey")]
    [DataRow("OrderX--ConnectionStrings--Database")]
    [DataRow("Order-ConnectionStrings")]
    [DataRow("Shared--ConnectionStrings--RabbitMQ")]
    public void Load_ShouldSkipOtherSecrets(string name)
    {
        // Arrange
        var secret = new SecretProperties(name);

        // Act
        var loaded = order.Load(secret);

        // Assert
        loaded.ShouldBeFalse();
    }

    [TestMethod]
    [DataRow("Order--ConnectionStrings--Database", "ConnectionStrings:Database")]
    [DataRow("Order--Encryption--Keys--v1--WrappedKey", "Encryption:Keys:v1:WrappedKey")]
    [DataRow("Order--Encryption--ActiveVersion", "Encryption:ActiveVersion")]
    public void GetKey_ShouldDropThePrefix_AndReadDashesAsSections(string name, string key)
    {
        // Arrange
        var secret = new KeyVaultSecret(name, "value");

        // Act
        var result = order.GetKey(secret);

        // Assert
        result.ShouldBe(key);
    }

    [TestMethod]
    public void AddKeyVaultSecrets_ShouldAddNothing_WithoutAVaultUri()
    {
        // Arrange
        var configuration = new ConfigurationManager();
        var before = configuration.Sources.Count;

        // Act
        configuration.AddKeyVaultSecrets("Order.Api");

        // Assert
        configuration.Sources.Count.ShouldBe(before);
    }
}
