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
        Task<(RouteConfig[] routeConfig, ClusterConfig[] clusterConfig)> FetchActiveProxyConfigurationAsync();
        Task<Result> ReloadProxyConfigurationAsync();
    }
    public class ReverseProxyConfigProviderManager(IServiceProvider serviceProvider,
        IRepository<Data.Route> routeRepository,
        ILogger<ReverseProxyConfigProviderManager> logger,
        IAuditService auditService,
        ICustomTelemetryService telemetryService) : IReverseProxyConfigProviderManager
    {
        public async Task<(RouteConfig[] routeConfig, ClusterConfig[] clusterConfig)> FetchActiveProxyConfigurationAsync()
        {
            var routeConfig = await routeRepository.Query(_ => _.Where(x => x.IsActive), "Cluster", "Cluster.Destinations").ToListAsync();

            routeConfig = routeConfig.Where(_ => _.Cluster != null).ToList();

            var clusterConfig = routeConfig.Where(_ => _.Cluster != null)
                .Select(c => c.Cluster!)
                .Distinct()
                .ToList();

            return ([.. routeConfig.Select(_ => _.ToRoutConfig())],
                [.. clusterConfig.Select(_ => _.ToClusterConfig())]);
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
