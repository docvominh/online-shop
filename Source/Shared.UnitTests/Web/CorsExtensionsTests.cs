using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

using Shared.Web;

using Shouldly;

namespace Shared.UnitTests.Web;

[TestClass]
public sealed class CorsExtensionsTests
{
    private const string Store = "https://localhost:4200";

    [TestMethod]
    public void AddConfiguredCors_ShouldAllowConfiguredOrigins_WithAnyHeaderAndMethod()
    {
        // Arrange
        var configuration = Configuration(("Cors:AllowedOrigins:0", Store), ("Cors:AllowedOrigins:1", "https://shop.test"));

        // Act
        var policy = DefaultPolicy(configuration);

        // Assert
        policy.Origins.ShouldBe([Store, "https://shop.test"]);
        policy.AllowAnyHeader.ShouldBeTrue();
        policy.AllowAnyMethod.ShouldBeTrue();
        policy.SupportsCredentials.ShouldBeFalse();
    }

    [TestMethod]
    public void AddConfiguredCors_ShouldRejectOtherOrigins()
    {
        // Arrange
        var configuration = Configuration(("Cors:AllowedOrigins:0", Store));

        // Act
        var policy = DefaultPolicy(configuration);

        // Assert
        policy.IsOriginAllowed("https://evil.test").ShouldBeFalse();
        policy.IsOriginAllowed("http://localhost:4200").ShouldBeFalse();
    }

    [TestMethod]
    public void AddConfiguredCors_ShouldAllowNoOrigin_WhenNoneAreConfigured()
    {
        // Arrange
        var configuration = Configuration();

        // Act
        var policy = DefaultPolicy(configuration);

        // Assert
        policy.Origins.ShouldBeEmpty();
        policy.AllowAnyOrigin.ShouldBeFalse();
        policy.IsOriginAllowed(Store).ShouldBeFalse();
    }

    private static IConfiguration Configuration(params (string Key, string Value)[] settings) =>
        new ConfigurationBuilder()
            .AddInMemoryCollection(settings.Select(setting => KeyValuePair.Create(setting.Key, (string?)setting.Value)))
            .Build();

    private static CorsPolicy DefaultPolicy(IConfiguration configuration)
    {
        var options = new ServiceCollection().AddConfiguredCors(configuration).BuildServiceProvider()
            .GetRequiredService<IOptions<CorsOptions>>().Value;
        return options.GetPolicy(options.DefaultPolicyName).ShouldNotBeNull();
    }
}
