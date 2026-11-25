using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

using OpenTelemetry.Exporter;
using OpenTelemetry.Logs;
using OpenTelemetry.Resources;

namespace Shared.Observability;

public static class ObservabilityExtensions
{
    public const string LogsEndpointKey = "OpenTelemetry:LogsEndpoint";

    // Sends the service's logs to an OTLP endpoint as well as the console, e.g. Loki's own (compose.yaml):
    //   OpenTelemetry:LogsEndpoint  http://localhost:3100/otlp/v1/logs; not set means console only.
    // Log scopes go along as attributes, so the CorrelationId of an order purchase (CorrelationLogging) can be searched,
    // e.g. in Grafana: {service_name="Order.Api"} | CorrelationId="<orderId>".
    public static IHostApplicationBuilder AddObservability(this IHostApplicationBuilder builder)
    {
        if (builder.Configuration[LogsEndpointKey] is not { Length: > 0 } endpoint)
        {
            return builder;
        }

        builder.Logging.AddOpenTelemetry(logging =>
            {
                logging.IncludeScopes = true;
                logging.IncludeFormattedMessage = true;
                logging.SetResourceBuilder(ResourceBuilder.CreateDefault().AddService(builder.Environment.ApplicationName));
                logging.AddOtlpExporter(otlp =>
                    {
                        otlp.Endpoint = new Uri(endpoint);
                        otlp.Protocol = OtlpExportProtocol.HttpProtobuf;
                    }
                );
            }
        );

        return builder;
    }
}
