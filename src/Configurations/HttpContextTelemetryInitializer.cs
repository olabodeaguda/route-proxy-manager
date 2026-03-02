using Microsoft.ApplicationInsights.Channel;
using Microsoft.ApplicationInsights.DataContracts;
using Microsoft.ApplicationInsights.Extensibility;

namespace RouterProxyManager.Configurations
{
    public class HttpContextTelemetryInitializer : ITelemetryInitializer
    {
        private const string CorrelationIdHeader = "X-Correlation-ID";
        private readonly IHttpContextAccessor _httpContextAccessor;

        public HttpContextTelemetryInitializer(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public void Initialize(ITelemetry telemetry)
        {
            var httpContext = _httpContextAccessor.HttpContext;
            if (httpContext == null)
            {
                return;
            }

            if (telemetry is ISupportProperties supportProperties)
            {
                supportProperties.Properties["RequestPath"] = httpContext.Request.Path;
                supportProperties.Properties["RequestMethod"] = httpContext.Request.Method;
                supportProperties.Properties["EndpointName"] = httpContext.GetEndpoint()?.DisplayName ?? "unknown";
                supportProperties.Properties["HasQueryString"] = (!string.IsNullOrWhiteSpace(httpContext.Request.QueryString.Value)).ToString();
                supportProperties.Properties["QueryParamCount"] = httpContext.Request.Query.Count.ToString();

                var correlationId = httpContext.Request.Headers[CorrelationIdHeader].ToString();
                if (!string.IsNullOrWhiteSpace(correlationId))
                {
                    supportProperties.Properties["CorrelationId"] = correlationId;
                }
            }

            if (telemetry is RequestTelemetry requestTelemetry)
            {
                var routeValues = httpContext.Request.RouteValues;
                if (routeValues.TryGetValue("controller", out var controller) && controller is not null)
                {
                    requestTelemetry.Properties["Controller"] = controller.ToString()!;
                }

                if (routeValues.TryGetValue("action", out var action) && action is not null)
                {
                    requestTelemetry.Properties["Action"] = action.ToString()!;
                }
            }
        }
    }
}
