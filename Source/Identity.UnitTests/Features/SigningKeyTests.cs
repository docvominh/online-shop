using System.Security.Cryptography;

using Identity.Api.Features.Keys;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

using Moq;

using Shouldly;

namespace Identity.UnitTests.Features;

[TestClass]
public sealed class SigningKeyTests
{
    [TestMethod]
    public void Load_ShouldUseTheConfiguredKey()
    {
        // Arrange
        using var rsa = RSA.Create(2048);
        var configuration = Configuration(rsa.ExportPkcs8PrivateKeyPem());

        // Act
        var key = SigningKey.Load(configuration, Environment(Environments.Production));

        // Assert
        key.PublicKey.N.ShouldBe(Microsoft.IdentityModel.Tokens.Base64UrlEncoder.Encode(rsa.ExportParameters(false).Modulus));
    }

    [TestMethod]
    public void Load_ShouldFail_OutsideDevelopment_WithoutAKey()
    {
        // Arrange
        var configuration = Configuration(null);

        // Act
        var load = () => SigningKey.Load(configuration, Environment(Environments.Production));

        // Assert
        load.ShouldThrow<InvalidOperationException>().Message.ShouldContain("Jwt:SigningKey");
    }

    [TestMethod]
    public void DevelopmentKey_ShouldBeCreatedOnce_AndReusedAfterARestart()
    {
        // Arrange
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString(), "key.pem");

        try
        {
            // Act
            var first = SigningKey.DevelopmentKey(path);
            var second = SigningKey.DevelopmentKey(path);

            // Assert
            first.ShouldStartWith("-----BEGIN PRIVATE KEY-----");
            second.ShouldBe(first);
            if (!OperatingSystem.IsWindows())
            {
                File.GetUnixFileMode(path).ShouldBe(UnixFileMode.UserRead | UnixFileMode.UserWrite);
            }
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, recursive: true);
        }
    }

    private static IConfiguration Configuration(string? pem) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Jwt:SigningKey"] = pem }).Build();

    private static IHostEnvironment Environment(string name) => Mock.Of<IHostEnvironment>(environment => environment.EnvironmentName == name);
}
