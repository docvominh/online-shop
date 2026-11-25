using Microsoft.Extensions.Logging;

namespace Shared.Observability;

// An order purchase's correlation id is its OrderId: the saga's correlation id, carried by every message about the
// order (Shared.Contracts.IOrderMessage) and in the customer's order link. Inside the scope, every log line in this
// service is tagged CorrelationId = the order's id, so Grafana finds one purchase across all services.
public static class CorrelationLogging
{
    public const string Key = "CorrelationId";

    public static IDisposable? BeginCorrelationScope(this ILogger logger, Guid orderId) =>
        logger.BeginScope(new Dictionary<string, object> { [Key] = orderId.ToString() });
}
