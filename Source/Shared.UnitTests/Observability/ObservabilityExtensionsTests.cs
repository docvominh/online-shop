using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Shared.Observability;

using Shouldly;

namespace Shared.UnitTests.Observability;

[TestClass]
public sealed class ObservabilityExtensionsTests
{
    [TestMethod]
    public async Task AddObservability_ShouldSendLogsToOpenTelemetry_WhenTheEndpointIsSet()
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.Configuration[ObservabilityExtensions.LogsEndpointKey] = "http://localhost:3100/otlp/v1/logs";

        // Act
        builder.AddObservability();

        // Assert
        await using var app = builder.Build();
        ProviderNames(app).ShouldContain(name => name.Contains("OpenTelemetry"));
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("")]
    public async Task AddObservability_ShouldKeepLogsOnTheConsoleOnly_WithoutAnEndpoint(string? endpoint)
    {
        // Arrange
        var builder = WebApplication.CreateBuilder();
        builder.Configuration[ObservabilityExtensions.LogsEndpointKey] = endpoint;

        // Act
        builder.AddObservability();

        // Assert
        await using var app = builder.Build();
        ProviderNames(app).ShouldNotContain(name => name.Contains("OpenTelemetry"));
    }

    private static List<string> ProviderNames(WebApplication app) =>
        app.Services.GetServices<ILoggerProvider>().Select(provider => provider.GetType().Name).ToList();
}
