using OnnexRouterProvider.Data;
using OnnexRouterProvider.Data.Repositories;
using OnnexRouterProvider.DTOs;
using OnnexRouterProvider.Exceptions;
using OnnexRouterProvider.Models;
using OnnexRouterProvider.Services;
using Microsoft.EntityFrameworkCore;

namespace OnnexRouterProvider.Managers
{
    public interface IHealthCheckManager
    {
        Task<Result<HealthCheckConfigDTO>> GetByClusterIdAsync(long clusterId);
        Task<Result<HealthCheckConfigDTO>> CreateOrUpdateAsync(long clusterId, bool enableActive, string? activePath, int activeInterval, int activeTimeout, bool enablePassive, int passiveThreshold, int passiveWindow);
        Task<Result> DeleteAsync(long clusterId);
    }

    public class HealthCheckManager : IHealthCheckManager
    {
        private readonly IRepository<HealthCheckConfig> _healthCheckRepository;
        private readonly IRepository<Cluster> _clusterRepository;
        private readonly ICurrentUserContextService _currentUserService;
        private readonly IAuditService _auditService;
        private readonly IReverseProxyConfigProviderManager _configProviderManager;

        public HealthCheckManager(
            IRepository<HealthCheckConfig> healthCheckRepository,
            IRepository<Cluster> clusterRepository,
            ICurrentUserContextService currentUserService,
            IAuditService auditService,
            IReverseProxyConfigProviderManager configProviderManager)
        {
            _healthCheckRepository = healthCheckRepository;
            _clusterRepository = clusterRepository;
            _currentUserService = currentUserService;
            _auditService = auditService;
            _configProviderManager = configProviderManager;
        }

        public async Task<Result<HealthCheckConfigDTO>> GetByClusterIdAsync(long clusterId)
        {
            var healthCheck = await _healthCheckRepository.Query(q => q.Where(x => x.ClusterId == clusterId), Array.Empty<string>()).FirstOrDefaultAsync();
            
            if (healthCheck == null)
                return Result<HealthCheckConfigDTO>.Fail(new Error("NotFound", "Health check configuration not found"));

            return Result<HealthCheckConfigDTO>.Success(healthCheck.ToModel());
        }

        public async Task<Result<HealthCheckConfigDTO>> CreateOrUpdateAsync(
            long clusterId,
            bool enableActive,
            string? activePath,
            int activeInterval,
            int activeTimeout,
            bool enablePassive,
            int passiveThreshold,
            int passiveWindow)
        {
            var cluster = await _clusterRepository.GetByIdAsync(clusterId);
            if (cluster == null)
                return Result<HealthCheckConfigDTO>.Fail(ClusterError.NotFound);

            var userName = _currentUserService.GetUserName();
            var existingHealthCheck = await _healthCheckRepository.Query(q => q.Where(x => x.ClusterId == clusterId), Array.Empty<string>()).FirstOrDefaultAsync();

            if (existingHealthCheck != null)
            {
                var oldValue = existingHealthCheck.ToModel();
                existingHealthCheck.Update(enableActive, activePath, activeInterval, activeTimeout, enablePassive, passiveThreshold, passiveWindow, userName);
                await _healthCheckRepository.UpdateAsync(existingHealthCheck);
                
                await _auditService.LogAsync("HealthCheckConfig", existingHealthCheck.Id, "Update", oldValue, existingHealthCheck.ToModel());
                
                // Reload YARP configuration to apply health check changes
                await _configProviderManager.ReloadProxyConfigurationAsync();
                
                return Result<HealthCheckConfigDTO>.Success(existingHealthCheck.ToModel());
            }
            else
            {
                var newHealthCheck = HealthCheckConfig.Create(clusterId, enableActive, activePath, activeInterval, activeTimeout, enablePassive, passiveThreshold, passiveWindow, userName);
                await _healthCheckRepository.AddAsync(newHealthCheck);
                
                await _auditService.LogAsync("HealthCheckConfig", newHealthCheck.Id, "Create", null, newHealthCheck.ToModel());
                
                // Reload YARP configuration to apply health check changes
                await _configProviderManager.ReloadProxyConfigurationAsync();
                
                return Result<HealthCheckConfigDTO>.Success(newHealthCheck.ToModel());
            }
        }

        public async Task<Result> DeleteAsync(long clusterId)
        {
            var healthCheck = await _healthCheckRepository.Query(q => q.Where(x => x.ClusterId == clusterId), Array.Empty<string>()).FirstOrDefaultAsync();
            
            if (healthCheck == null)
                return Result.Fail(new Error("NotFound", "Health check configuration not found"));

            var oldValue = healthCheck.ToModel();
            await _healthCheckRepository.DeleteAsync(healthCheck);
            
            await _auditService.LogAsync("HealthCheckConfig", healthCheck.Id, "Delete", oldValue, null);
            
            // Reload YARP configuration
            await _configProviderManager.ReloadProxyConfigurationAsync();
            
            return Result.Success();
        }
    }
}
