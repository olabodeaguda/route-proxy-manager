using Microsoft.EntityFrameworkCore;
using RouterProxyManager.Data.Repositories;
using RouterProxyManager.Exceptions;
using RouterProxyManager.Models;
using RouterProxyManager.Services;
using Yarp.ReverseProxy.Configuration;

namespace RouterProxyManager.Managers
{
    public interface IReverseProxyConfigProviderManager
    {
        Task<(RouteConfig[] routeConfig, ClusterConfig[] clusterConfig)> FetchActiveProxyConfigurationAsync(CancellationToken cancellationToken = default);
        Task<Result> ReloadProxyConfigurationAsync();
    }
    public class ReverseProxyConfigProviderManager(IServiceProvider serviceProvider,
        IRepository<Data.Route> routeRepository,
        ILogger<ReverseProxyConfigProviderManager> logger,
        IAuditService auditService,
        ICustomTelemetryService telemetryService) : IReverseProxyConfigProviderManager
    {
        public async Task<(RouteConfig[] routeConfig, ClusterConfig[] clusterConfig)> FetchActiveProxyConfigurationAsync(CancellationToken cancellationToken = default)
        {
            // Filter at database level and use AsNoTracking for read-only queries
            var routes = await routeRepository.Query(
                _ => _.AsNoTracking().Where(x => x.IsActive && x.ClusterId != null), 
                "Cluster", "Cluster.Destinations"
            ).ToListAsync(cancellationToken);

            // Filter out routes with null clusters (handles orphaned foreign keys)
            routes = routes.Where(r => r.Cluster != null).ToList();

            // Use DistinctBy with key selector for better performance
            var clusters = routes
                .Select(r => r.Cluster!)
                .DistinctBy(c => c.Id)
                .ToList();

            return (
                routes.Select(r => r.ToRoutConfig()).ToArray(),
                clusters.Select(c => c.ToClusterConfig()).ToArray()
            );
        }

        public async Task<Result> ReloadProxyConfigurationAsync()
        {
            try
            {
                var (routeConfig, clusterConfig) = await FetchActiveProxyConfigurationAsync();

                serviceProvider.GetRequiredService<InMemoryConfigProvider>().Update(routeConfig, clusterConfig);
                
                await auditService.LogAsync("ProxyConfiguration", 0, "Sync", null, null, 
                    $"Synced {routeConfig.Length} routes and {clusterConfig.Length} clusters");
                
                return Result.Success();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, $"Error at {nameof(ReloadProxyConfigurationAsync)}");
                return Result.Fail(RouteConfigProviderManagerError.RouteMemoryUpdateFailed);
            }
        }
    }
}
