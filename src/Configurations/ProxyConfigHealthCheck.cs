using Microsoft.Extensions.Diagnostics.HealthChecks;
using RouterProxyManager.Managers;
using System.Diagnostics;

namespace RouterProxyManager.Configurations
{
    public class ProxyConfigHealthCheck(
        IReverseProxyConfigProviderManager configProviderManager, 
        ILogger<ProxyConfigHealthCheck> logger) : IHealthCheck
    {
        public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
        {
            var stopwatch = Stopwatch.StartNew();
            logger.LogInformation("Health check started at {Timestamp}", DateTime.UtcNow);

            try
            {
                // Enforce a hard timeout so upstream gateways don't wait for stalled DB calls.
                using var cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                cts.CancelAfter(TimeSpan.FromSeconds(5));
                
                var dbQueryStart = Stopwatch.StartNew();
                var (routeConfig, clusterConfig) = await configProviderManager
                    .FetchActiveProxyConfigurationAsync(cts.Token)
                    .WaitAsync(TimeSpan.FromSeconds(5), cancellationToken);
                dbQueryStart.Stop();

                logger.LogInformation(
                    "Database query completed in {ElapsedMs}ms. Routes: {RouteCount}, Clusters: {ClusterCount}",
                    dbQueryStart.ElapsedMilliseconds,
                    routeConfig.Length,
                    clusterConfig.Length);
                
                HealthCheckResult result;
                if (routeConfig.Length == 0 && clusterConfig.Length == 0)
                {
                    result = HealthCheckResult.Healthy("No active routes or clusters configured");
                    logger.LogInformation("Health check completed with empty database in {TotalMs}ms", stopwatch.ElapsedMilliseconds);
                }
                else
                {
                    var data = new Dictionary<string, object>
                    {
                        { "routeCount", routeConfig.Length },
                        { "clusterCount", clusterConfig.Length },
                        { "queryDurationMs", dbQueryStart.ElapsedMilliseconds }
                    };
                    result = HealthCheckResult.Healthy("Proxy configuration is healthy", data);
                    logger.LogInformation("Health check completed successfully in {TotalMs}ms", stopwatch.ElapsedMilliseconds);
                }

                stopwatch.Stop();
                return result;
            }
            catch (TimeoutException)
            {
                stopwatch.Stop();
                logger.LogWarning("Health check hard-timeout exceeded after {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);
                return HealthCheckResult.Degraded("Health check hard-timeout exceeded");
            }
            catch (OperationCanceledException)
            {
                stopwatch.Stop();
                logger.LogWarning("Health check timed out after {ElapsedMs}ms", stopwatch.ElapsedMilliseconds);
                return HealthCheckResult.Degraded("Health check timed out - database may be slow or unreachable");
            }
            catch (Exception ex)
            {
                stopwatch.Stop();
                logger.LogError(ex, 
                    "Health check failed after {ElapsedMs}ms. Error: {ErrorMessage}", 
                    stopwatch.ElapsedMilliseconds, 
                    ex.Message);
                
                return HealthCheckResult.Unhealthy("Failed to fetch proxy configuration", ex);
            }
        }
    }
}
