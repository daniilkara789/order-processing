using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

using Npgsql;

using OpenTelemetry;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

namespace ServiceDefaults.Telemetry
{
    public static class TelemetryExtensions
    {
        // Must be equal to the source name in the Messaging library, which does not depend on this one
        private const string MESSAGING_SOURCE_NAME = "OrderProcessing.Messaging";
        private const string EXPORTER_ENDPOINT_KEY = "OTEL_EXPORTER_OTLP_ENDPOINT";
        private const string HEALTH_PATH = "/health";

        /// <summary>
        /// Collects traces, metrics and logs. They are sent only if the standard OTLP address is configured
        /// </summary>
        /// <param name="builder">Application builder</param>
        /// <param name="serviceName">Name of the service in the telemetry</param>
        public static WebApplicationBuilder AddTelemetry(this WebApplicationBuilder builder, string serviceName)
        {
            builder.Logging.AddOpenTelemetry(options =>
            {
                options.IncludeFormattedMessage = true;
                options.IncludeScopes = true;
            });

            OpenTelemetryBuilder telemetry = builder.Services.AddOpenTelemetry()
                .ConfigureResource(resource => resource.AddService(serviceName))
                .WithMetrics(metrics => metrics
                    .AddAspNetCoreInstrumentation()
                    .AddHttpClientInstrumentation()
                    .AddRuntimeInstrumentation())
                .WithTracing(tracing => tracing
                    .SetSampler(new ParentBasedSampler(new BackgroundQuerySampler()))
                    .AddSource(MESSAGING_SOURCE_NAME)
                    .AddAspNetCoreInstrumentation(options =>
                        options.Filter = context => !context.Request.Path.StartsWithSegments(HEALTH_PATH))
                    .AddHttpClientInstrumentation()
                    .AddNpgsql());

            if (!string.IsNullOrWhiteSpace(builder.Configuration[EXPORTER_ENDPOINT_KEY]))
            {
                telemetry.UseOtlpExporter();
            }

            return builder;
        }
    }
}
