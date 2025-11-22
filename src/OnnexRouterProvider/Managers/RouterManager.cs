using Microsoft.EntityFrameworkCore;
using OnnexRouterProvider.Data;
using OnnexRouterProvider.Data.Repositories;
using OnnexRouterProvider.DTOs;
using OnnexRouterProvider.Exceptions;
using OnnexRouterProvider.Models;
using OnnexRouterProvider.Services;
using Route = OnnexRouterProvider.Data.Route;

namespace OnnexRouterProvider.Managers
{
    public interface IRouterManager
    {
        Task<Result<RouteDTO>> ActivateOrDeactivateAsync(long id, bool isActive);
        Task<Result<RouteDTO>> CreateAsync(long clusterId, string routeName, string authorizationPolicy, string corsPolicy, string? match, string? pathRemovePrefix);
        Task<Pageable<RouteDTO>> FilterAsync(string? query, int pageNumber, int pageSize);
        Task<Result<RouteDTO>> GetByIdAsync(long id);
        Task<Result<RouteDTO>> UpdateAsync(long id, long clusterId, string routeName, string authorizationPolicy, string corsPolicy, string? match, string? pathRemovePrefix);
    }

    public class RouterManager(IRepository<Route> _routeRepository,
        IRepository<Cluster> _clusterRepository, 
        ILogger<RouterManager> _logger,
        ICurrentUserContextService _currentUserContextService,
        IAuditService _auditService) : IRouterManager
    {
        public async Task<Result<RouteDTO>> ActivateOrDeactivateAsync(long id, bool isActive)
        {
            var route = await _routeRepository.GetByIdAsync(id);
            if(route == null)
            {
                _logger.LogError("Route with id {id} not found.", id);
                return Result<RouteDTO>.Fail(RouterError.NotFound);
            }

            var oldValue = route.ToModel();
            route.UpdateStatus(isActive, _currentUserContextService.GetUserName());

            var result = await _routeRepository.UpdateAsync(route);

            if (!result)
            {
                _logger.LogError("Failed to update route with id {id}.", id);
                return Result<RouteDTO>.Fail(RouterError.UpdateFailed);
            }

            await _auditService.LogAsync("Route", id, isActive ? "Activate" : "Deactivate", oldValue, route.ToModel());
            return Result<RouteDTO>.Success(route.ToModel(), "Route status updated successfully.");
        }

        public async Task<Result<RouteDTO>> CreateAsync(long clusterId, string routeName, string authorizationPolicy, string corsPolicy, string? match, string? pathRemovePrefix)
        {
            var cluster = await _clusterRepository.GetByIdAsync(clusterId);
            if (cluster == null)
            {
                _logger.LogError("Cluster with id {clusterId} not found.",clusterId);
                return Result<RouteDTO>.Fail(ClusterError.NotFound);
            }

            var exsitingRoute = await _routeRepository.GetSingleAsync(x => x.Where(_=> _.RouteName == routeName && _.ClusterId == clusterId));
            if(exsitingRoute != null)
            {
                _logger.LogError("Route with name {routeName} already exists in cluster {clusterId}.", routeName, clusterId);
                return Result<RouteDTO>.Fail(RouterError.AlreadyExists);
            }

           var newRoute = Route.Create(routeName, authorizationPolicy, corsPolicy, match, clusterId, _currentUserContextService.GetUserName(), pathRemovePrefix);

            var result = await _routeRepository.AddAsync(newRoute);
            if (result == null)
            {
                _logger.LogError("Failed to create route with name {routeName}.", routeName);
                return Result<RouteDTO>.Fail(RouterError.CreateFailed);
            }
            _logger.LogInformation("Route with name {routeName} created successfully.", routeName);
            await _auditService.LogAsync("Route", result.Id, "Create", null, result.ToModel());
            return Result<RouteDTO>.Success(result.ToModel(), "Route created successfully.");
        }

        public async Task<Pageable<RouteDTO>> FilterAsync(string? filter, int pageNumber, int pageSize)
        {
            var result = await _routeRepository.GetAllAsync(query =>
            {
                if (!string.IsNullOrEmpty(filter))
                {
                    query = query.Where(x =>
                        x.RouteName.Contains(filter) ||
                        x.AuthorizationPolicy.Contains(filter) ||
                        x.Match!.Contains(filter) ||
                        x.CorsPolicy.Contains(filter));

                }
                return query.Include(_ => _.Cluster);
            }, pageNumber, pageSize);

            return Pageable<RouteDTO>.Create(
                [.. result.Data.Select(x => x.ToModel())],
                result.TotalItems,
                pageNumber,
                pageSize
            );
        }

        public async Task<Result<RouteDTO>> GetByIdAsync(long id)
        {
            var route = await _routeRepository.GetByIdAsync(id);
            if (route == null)
            {
                _logger.LogError("Route with id {id} not found.", id);
                return Result<RouteDTO>.Fail(RouterError.NotFound);
            }

            return Result<RouteDTO>.Success(route.ToModel(), "Route retrieved successfully.");
        }

        public async Task<Result<RouteDTO>> UpdateAsync(long id, long clusterId, string routeName, string authorizationPolicy, string corsPolicy, string? match, string? pathRemovePrefix)
        {
            var route = await _routeRepository.GetByIdAsync(id);
            if(route == null)
            {
                _logger.LogError("Route with id {id} not found.", id);
                return Result<RouteDTO>.Fail(RouterError.NotFound);
            }

            var cluster = await _clusterRepository.GetByIdAsync(clusterId);
            if (cluster == null)
            {
                _logger.LogError("Cluster with id {clusterId} not found.", clusterId);
                return Result<RouteDTO>.Fail(ClusterError.NotFound);
            }

            var oldValue = route.ToModel();
            route.Update(clusterId, routeName, authorizationPolicy, corsPolicy, match, _currentUserContextService.GetUserName(), pathRemovePrefix);
            var result = await _routeRepository.UpdateAsync(route);

            if (!result)
            {
                _logger.LogError("Failed to update route with route {routeName}.", routeName);
                return Result<RouteDTO>.Fail(RouterError.UpdateFailed);
            }
            _logger.LogInformation("Route with route {routeName} updated successfully.", routeName);
            await _auditService.LogAsync("Route", id, "Update", oldValue, route.ToModel());
            return Result<RouteDTO>.Success(route.ToModel(), "Route updated successfully.");
        }
    }
}
