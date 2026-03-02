using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;

namespace RouterProxyManager.Configurations
{
    public class RequestTelemetryEnrichmentMiddleware
    {
        private const string CorrelationIdHeader = "X-Correlation-ID";
        private readonly RequestDelegate _next;
        private readonly TelemetryClient _telemetryClient;

        public RequestTelemetryEnrichmentMiddleware(RequestDelegate next, TelemetryClient telemetryClient)
        {
            _next = next;
            _telemetryClient = telemetryClient;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            if (ShouldSkip(context.Request.Path))
            {
                await _next(context);
                return;
            }

            var startedAt = DateTimeOffset.UtcNow;
            var stopwatch = System.Diagnostics.Stopwatch.StartNew();

            try
            {
                await _next(context);
            }
            finally
            {
                stopwatch.Stop();

                var endpointName = context.GetEndpoint()?.DisplayName ?? "unknown";
                var correlationId = context.Request.Headers[CorrelationIdHeader].ToString();

                if (context.Features.Get<RequestTelemetry>() is { } requestTelemetry)
                {
                    requestTelemetry.Properties["RequestPath"] = context.Request.Path;
                    requestTelemetry.Properties["RequestMethod"] = context.Request.Method;
                    requestTelemetry.Properties["EndpointName"] = endpointName;
                    if (!string.IsNullOrWhiteSpace(correlationId))
                    {
                        requestTelemetry.Properties["CorrelationId"] = correlationId;
                    }
                }

                var eventProperties = new Dictionary<string, string>
                {
                    ["Path"] = context.Request.Path,
                    ["Method"] = context.Request.Method,
                    ["StatusCode"] = context.Response.StatusCode.ToString(),
                    ["EndpointName"] = endpointName,
                    ["HasQueryString"] = (!string.IsNullOrWhiteSpace(context.Request.QueryString.Value)).ToString(),
                    ["QueryParamCount"] = context.Request.Query.Count.ToString()
                };

                if (!string.IsNullOrWhiteSpace(correlationId))
                {
                    eventProperties["CorrelationId"] = correlationId;
                }

                if (context.Request.RouteValues.TryGetValue("controller", out var controller) && controller is not null)
                {
                    eventProperties["Controller"] = controller.ToString()!;
                }

                if (context.Request.RouteValues.TryGetValue("action", out var action) && action is not null)
                {
                    eventProperties["Action"] = action.ToString()!;
                }

                var eventMetrics = new Dictionary<string, double>
                {
                    ["DurationMs"] = stopwatch.Elapsed.TotalMilliseconds
                };

                _telemetryClient.TrackEvent("ApiRequestTimeline", eventProperties, eventMetrics);
            }
        }

        private static bool ShouldSkip(PathString path)
        {
            return path.StartsWithSegments("/health", StringComparison.OrdinalIgnoreCase)
                || path.StartsWithSegments("/swagger", StringComparison.OrdinalIgnoreCase)
                || path.StartsWithSegments("/openapi", StringComparison.OrdinalIgnoreCase);
        }
    }
}
