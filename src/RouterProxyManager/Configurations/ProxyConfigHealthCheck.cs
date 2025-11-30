using Microsoft.Extensions.Diagnostics.HealthChecks;
using RouterProxyManager.Managers;

namespace RouterProxyManager.Configurations
{
    public class ProxyConfigHealthCheck(IReverseProxyConfigProviderManager configProviderManager) : IHealthCheck
    {
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            try
            {
                var (routeConfig, clusterConfig) = await configProviderManager.FetchActiveProxyConfigurationAsync();
                
                if (routeConfig.Length == 0 && clusterConfig.Length == 0)
                {
                    return HealthCheckResult.Degraded("No active routes or clusters configured");
                }

                var data = new Dictionary<string, object>
                {
                    { "routeCount", routeConfig.Length },
                    { "clusterCount", clusterConfig.Length }
                };

                return HealthCheckResult.Healthy("Proxy configuration is healthy", data);
            }
            catch (Exception ex)
            {
                return HealthCheckResult.Unhealthy("Failed to fetch proxy configuration", ex);
            }
        }
    }
}
