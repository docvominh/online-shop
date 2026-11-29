using System.Net;
using System.Net.Http.Json;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;

using Shared.Observability;

using Shouldly;

using static Shared.Observability.HealthCheckExtensions;

namespace Shared.UnitTests.Observability;

[TestClass]
public sealed class HealthCheckExtensionsTests
{
    private const string Secret = "secret host db1";

    [TestMethod]
    public async Task Ready_ShouldReturn503_WithEveryCheck_ButNoErrorText_WhenACheckFails()
    {
        // Arrange
        await using var app = await StartAsync(failing: true);

        // Act
        var response = await app.GetTestClient().GetAsync(ReadyPath);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.ServiceUnavailable);
        var text = await response.Content.ReadAsStringAsync();
        text.ShouldNotContain(Secret);
        var body = (await response.Content.ReadFromJsonAsync<HealthResponse>())!;
        body.Status.ShouldBe("Unhealthy");
        body.Checks.Select(c => (c.Name, c.Status)).ShouldBe([("database", "Healthy"), ("messaging", "Unhealthy")], ignoreOrder: true);
    }

    [TestMethod]
    public async Task Ready_ShouldReturn200_WhenEveryCheckPasses()
    {
        // Arrange
        await using var app = await StartAsync(failing: false);

        // Act
        var response = await app.GetTestClient().GetAsync(ReadyPath);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        (await response.Content.ReadFromJsonAsync<HealthResponse>())!.Status.ShouldBe("Healthy");
    }

    [TestMethod]
    public async Task Live_ShouldReturn200_WithoutRunningTheChecks_EvenWhenOneFails()
    {
        // Arrange
        await using var app = await StartAsync(failing: true);

        // Act
        var response = await app.GetTestClient().GetAsync(LivePath);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = (await response.Content.ReadFromJsonAsync<HealthResponse>())!;
        body.Status.ShouldBe("Healthy");
        body.Checks.ShouldBeEmpty();
    }

    private static async Task<WebApplication> StartAsync(bool failing)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddHealthChecks()
            .AddCheck("database", () => HealthCheckResult.Healthy())
            .AddCheck("messaging", () => failing
                ? HealthCheckResult.Unhealthy(Secret, new InvalidOperationException(Secret))
                : HealthCheckResult.Healthy());
        var app = builder.Build();
        app.MapHealthEndpoints();
        await app.StartAsync();

        return app;
    }
}
