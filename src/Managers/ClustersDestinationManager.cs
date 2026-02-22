
using RouterProxyManager.Data;
using RouterProxyManager.Data.Repositories;
using RouterProxyManager.DTOs;
using RouterProxyManager.Exceptions;
using RouterProxyManager.Models;
using RouterProxyManager.Services;

namespace RouterProxyManager.Managers
{
    public interface IClustersDestinationManager
    {
        Task<Result<ClusterDestinationDTO>> ActivateOrDeactivateAsync(long id, bool v);
        Task<Result<ClusterDestinationDTO>> CreateDestinationAsync(long clusterId, string address, string? host, string? health);
        Task<Result<List<ClusterDestinationDTO>>> GetByClusterIdAsync(long clusterId);
        Task<Result<ClusterDestinationDTO>> UpdateDestinationAsync(long id, string address, string? host, string? health);
    }

    public class ClustersDestinationManager(IRepository<ClusterDestination> _clusterDestinationRepository,
        IRepository<Cluster> _clusterRepository, ILogger<ClustersDestinationManager> _logger, ICurrentUserContextService _currentUserContextService, IAuditService _auditService, ICustomTelemetryService _telemetryService) : IClustersDestinationManager
    {
        public async Task<Result<ClusterDestinationDTO>> ActivateOrDeactivateAsync(long id, bool isActive)
        {
            try
            {
                var clusterDestination = await _clusterDestinationRepository.GetByIdAsync(id);
                if (clusterDestination == null)
                {
                    _logger.LogError($"Cluster destination with id {id} not found.");
                    return Result<ClusterDestinationDTO>.Fail(ClusterDestinationError.NotFound);
                }
                var oldValue = clusterDestination.ToModel();
                clusterDestination.UpdateStatus(isActive, _currentUserContextService.GetUserName());

                var result = await _clusterDestinationRepository.UpdateAsync(clusterDestination);

                if (!result)
                {
                    _logger.LogError($"Failed to update cluster destination with id {id}.");
                    return Result<ClusterDestinationDTO>.Fail(ClusterDestinationError.UpdateFailed);
                }

                await _auditService.LogAsync("ClusterDestination", id, isActive ? "Activate" : "Deactivate", oldValue, clusterDestination.ToModel());
                return Result<ClusterDestinationDTO>.Success(clusterDestination.ToModel());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error occurred while activating/deactivating cluster destination with id {id}.");

                return Result<ClusterDestinationDTO>.Fail(ClusterDestinationError.UpdateFailed);
            }
        }
        
        public async Task<Result<ClusterDestinationDTO>> CreateDestinationAsync(long clusterId, string address, string? host, string? health)
        {
            var cluster = await _clusterRepository.GetByIdAsync(clusterId);
            if (cluster == null)
            {
                _logger.LogError($"Cluster with id {clusterId} not found.");
                return Result<ClusterDestinationDTO>.Fail(ClusterError.NotFound);
            }

            var destinationCluster = await _clusterDestinationRepository.GetSingleAsync(c => c.Where(_ => _.ClusterId == clusterId && _.Address == address));
            if (destinationCluster != null)
            {
                _logger.LogError($"Cluster destination with address {address} already exists in cluster {clusterId}.");
                return Result<ClusterDestinationDTO>.Fail(ClusterDestinationError.AlreadyExists);
            }

            var clusterDestination = ClusterDestination.Create(address, host, health, clusterId, _currentUserContextService.GetUserName());
            var result = await _clusterDestinationRepository.AddAsync(clusterDestination!);
            if (result == null)
            {
                _logger.LogError($"Failed to add cluster destination with address {address}.");
                return Result<ClusterDestinationDTO>.Fail(ClusterDestinationError.CreateFailed);
            }

            _logger.LogInformation($"Cluster destination with address {address} added successfully.");
            await _auditService.LogAsync("ClusterDestination", result.Id, "Create", null, result.ToModel());

            return Result<ClusterDestinationDTO>.Success(result.ToModel());
        }

        public async Task<Result<List<ClusterDestinationDTO>>> GetByClusterIdAsync(long clusterId)
        {
            var clusters = await _clusterDestinationRepository.GetAllAsync(c => c.Where(_ => _.ClusterId == clusterId));

            if (clusters == null || !clusters.Any())
            {
                _logger.LogError($"No cluster destinations found for cluster with id {clusterId}.");
                return Result<List<ClusterDestinationDTO>>.Success(new List<ClusterDestinationDTO>());
            }

            var clusterDestinations = clusters.Select(c => c.ToModel()).ToList();
            return Result<List<ClusterDestinationDTO>>.Success(clusterDestinations);
        }

        public async Task<Result<ClusterDestinationDTO>> UpdateDestinationAsync(long id, string address, string? host, string? health)
        {
            try
            {
                var clusterDestination = await _clusterDestinationRepository.GetByIdAsync(id);
                if (clusterDestination == null)
                {
                    _logger.LogError($"Cluster destination with id {id} not found.");
                    return Result<ClusterDestinationDTO>.Fail(ClusterDestinationError.NotFound);
                }

                var oldValue = clusterDestination.ToModel();
                clusterDestination.Update(address, host, health, _currentUserContextService.GetUserName());
                var result = await _clusterDestinationRepository.UpdateAsync(clusterDestination);

                if (!result)
                {
                    _logger.LogError($"Failed to update cluster destination with id {id}.");
                    return Result<ClusterDestinationDTO>.Fail(ClusterDestinationError.UpdateFailed);
                }
                await _auditService.LogAsync("ClusterDestination", id, "Update", oldValue, clusterDestination.ToModel());
                return Result<ClusterDestinationDTO>.Success(clusterDestination.ToModel());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error occurred while updating cluster destination with id {id}.");
                return Result<ClusterDestinationDTO>.Fail(ClusterDestinationError.UpdateFailed);
            }
        }
    }
}
