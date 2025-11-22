using Microsoft.EntityFrameworkCore;
using OnnexRouterProvider.Data.Repositories;
using OnnexRouterProvider.Exceptions;
using OnnexRouterProvider.Models;
using OnnexRouterProvider.Services;
using Yarp.ReverseProxy.Configuration;

namespace OnnexRouterProvider.Managers
{
    public interface IReverseProxyConfigProviderManager
    {
        Task<(RouteConfig[] routeConfig, ClusterConfig[] clusterConfig)> FetchActiveProxyConfigurationAsync();
        Task<Result> ReloadProxyConfigurationAsync();
    }
    public class ReverseProxyConfigProviderManager(IServiceProvider serviceProvider,
        IRepository<Data.Route> _routeRepository,
        ILogger<ReverseProxyConfigProviderManager> _logger,
        IAuditService _auditService) : IReverseProxyConfigProviderManager
    {
        public async Task<(RouteConfig[] routeConfig, ClusterConfig[] clusterConfig)> FetchActiveProxyConfigurationAsync()
        {
            var routeConfig = await _routeRepository.Query(_ => _.Where(x => x.IsActive), "Cluster", "Cluster.Destinations").ToListAsync();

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

                if (routeConfig.Length == 0)
                {
                    _logger.LogError("No active routes found.");
                    return Result.Fail(RouterError.NotFound);
                }
                if (clusterConfig.Length == 0)
                {
                    _logger.LogError("No active clusters found.");
                    return Result.Fail(ClusterError.NotFound);
                }

                serviceProvider.GetRequiredService<InMemoryConfigProvider>().Update(routeConfig, clusterConfig);
                
                await _auditService.LogAsync("ProxyConfiguration", 0, "Sync", null, null, 
                    $"Synced {routeConfig.Length} routes and {clusterConfig.Length} clusters");
                
                return Result.Success();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error at {nameof(ReloadProxyConfigurationAsync)}");
                return Result.Fail(RouteConfigProviderManagerError.RouteMemoryUpdateFailed);
            }
        }

    }
}
