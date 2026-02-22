using RouterProxyManager.Data;
using RouterProxyManager.Data.Repositories;
using RouterProxyManager.DTOs;
using RouterProxyManager.Exceptions;
using RouterProxyManager.Models;
using RouterProxyManager.Services;

namespace RouterProxyManager.Managers
{
    public interface IClustersManager
    {
        Task<Result<ClusterDTO>> ActivateOrDeactivateAsync(long id, bool updateStatus);
        Task<Result<ClusterDTO>> CreateAsync(string name, LoadBalancingEnum loadBalancingType);
        Task<Pageable<ClusterDTO>> FilterAsync(string? query, int pageNumber, int pageSize);
        Task<Result<ClusterDTO>> GetByIdAsync(long id);
        Task<Result<ClusterDTO>> UpdateAsync(long id, string name, LoadBalancingEnum loadBalancingType);
    }

    public class ClustersManager(IRepository<Cluster> _clusterRepository,
        ILogger<ClustersManager> _logger,
        ICurrentUserContextService _currentUserContextService,
        IAuditService _auditService,
        ICustomTelemetryService _telemetryService
        ) : IClustersManager
    {

        public async Task<Result<ClusterDTO>> ActivateOrDeactivateAsync(long id, bool updateStatus)
        {
            var cluster = await _clusterRepository.GetByIdAsync(id);
            if (cluster == null)
            {
                _logger.LogError($"Cluster with id {id} not found.");

                return Result<ClusterDTO>.Fail(ClusterError.NotFound);
            }

            var oldValue = cluster.ToModel();
            cluster.UpdateStatus(updateStatus, _currentUserContextService.GetUserName());

            var result = await _clusterRepository.UpdateAsync(cluster);
            if (!result)
            {
                _logger.LogError($"Failed to update cluster with id {id}.");
                return Result<ClusterDTO>.Fail(ClusterError.UpdateFailed);
            }

            await _auditService.LogAsync("Cluster", id, updateStatus ? "Activate" : "Deactivate", oldValue, cluster.ToModel());
            return Result<ClusterDTO>.Success(cluster.ToModel());
        }

        public async Task<Result<ClusterDTO>> CreateAsync(string name, LoadBalancingEnum loadBalancingType)
        {
            try
            {
                var existingCluster = await _clusterRepository.GetSingleAsync(c => c.Where(_ => _.ClusterName == name));
                if (existingCluster != null)
                {
                    _logger.LogError($"Cluster with name {name} already exists.");
                    return Result<ClusterDTO>.Fail(ClusterError.AlreadyExists);
                }

                var cluster = Cluster.Create(name, loadBalancingType, _currentUserContextService.GetUserName());
                var result = await _clusterRepository.AddAsync(cluster);
                if (result == null)
                {
                    _logger.LogError($"Failed to create cluster with name {name}.");
                    return Result<ClusterDTO>.Fail(ClusterError.CreateFailed);
                }

                await _auditService.LogAsync("Cluster", result.Id, "Create", null, result.ToModel());
                return Result<ClusterDTO>.Success(cluster.ToModel());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while creating cluster with name {name}.");
                return Result<ClusterDTO>.Fail(ClusterError.CreateFailed);
            }
        }

        public async Task<Pageable<ClusterDTO>> FilterAsync(string? query, int pageNumber, int pageSize)
        {
            var filter = await _clusterRepository.GetAllAsync(c =>
            {
                if (!string.IsNullOrEmpty(query))
                {
                    c = c.Where(_ => _.ClusterName.Contains(query) || _.LoadBalancingPolicy.ToString()!.Contains(query)).OrderBy(_=>_.ClusterName);
                }
                else
                {
                    c = c.OrderBy(_ => _.ClusterName);
                }
                return c;
            }, pageNumber, pageSize);
            return Pageable<ClusterDTO>.Create(filter.Data.Select(c => c.ToModel()).ToList(), filter.TotalItems, pageNumber, pageSize);
        }

        public async Task<Result<ClusterDTO>> GetByIdAsync(long id)
        {
            var cluster = await _clusterRepository.GetByIdAsync(id);
            if (cluster == null)
            {
                _logger.LogError($"Cluster with id {id} not found.");
                return Result<ClusterDTO>.Fail(ClusterError.NotFound);
            }

            _logger.LogInformation($"Cluster with id {id} found. Name: {cluster.ClusterName}, LoadBalancingType: {cluster.LoadBalancingPolicy}");
            return Result<ClusterDTO>.Success(cluster.ToModel());
        }

        public async Task<Result<ClusterDTO>> UpdateAsync(long id, string name, LoadBalancingEnum loadBalancingType)
        {
            try
            {
                var cluster = await _clusterRepository.GetByIdAsync(id);
                if (cluster == null)
                {
                    _logger.LogError($"Cluster with id {id} not found.");
                    return Result<ClusterDTO>.Fail(ClusterError.NotFound);
                }

                var oldValue = cluster.ToModel();
                cluster.Update(name, loadBalancingType, _currentUserContextService.GetUserName());
                var existingCluster = await _clusterRepository.UpdateAsync(cluster);
                if (!existingCluster)
                {
                    _logger.LogError($"Failed to update cluster with id {id}.");
                    return Result<ClusterDTO>.Fail(ClusterError.UpdateFailed);
                }

                _logger.LogInformation($"Cluster with id {id} updated. Name: {name}, LoadBalancingType: {loadBalancingType}");
                await _auditService.LogAsync("Cluster", id, "Update", oldValue, cluster.ToModel());
                return Result<ClusterDTO>.Success(cluster.ToModel());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"An error occurred while updating cluster with id {id}.");

                return Result<ClusterDTO>.Fail(ClusterError.UpdateFailed);
            }
        }
    }
}
