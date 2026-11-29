using System.Text.Json;

using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Shared.Observability;

public static class HealthCheckExtensions
{
    public const string LivePath = "/health/live";
    public const string ReadyPath = "/health/ready";

    private static readonly JsonSerializerOptions Json = new (JsonSerializerDefaults.Web);

    // /health/live: runs no checks, so it answers while the process does (Kubernetes liveness: restart when it doesn't).
    // /health/ready: runs every registered check (database, message bus, ...) (readiness: take the pod out of the load
    // balancer while a dependency is down, without restarting it). 503 when a check is Unhealthy.
    // Both are anonymous, so the body has each check's name, status and duration, never its error.
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapHealthChecks(LivePath, new HealthCheckOptions { Predicate = _ => false, ResponseWriter = WriteResponse }).AllowAnonymous();
        endpoints.MapHealthChecks(ReadyPath, new HealthCheckOptions { ResponseWriter = WriteResponse }).AllowAnonymous();

        return endpoints;
    }

    public static Task WriteResponse(HttpContext context, HealthReport report)
    {
        context.Response.ContentType = "application/json";
        var body = new HealthResponse(
            report.Status.ToString(),
            (int)report.TotalDuration.TotalMilliseconds,
            report.Entries.Select(e => new HealthCheckResponse(e.Key, e.Value.Status.ToString(), (int)e.Value.Duration.TotalMilliseconds)).ToList()
        );

        return context.Response.WriteAsJsonAsync(body, Json);
    }

    public sealed record HealthResponse(string Status, int DurationMs, IReadOnlyList<HealthCheckResponse> Checks);

    public sealed record HealthCheckResponse(string Name, string Status, int DurationMs);
}
