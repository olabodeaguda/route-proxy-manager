using Microsoft.EntityFrameworkCore;
using RouterProxyManager.Data;
using RouterProxyManager.Data.Repositories;
using RouterProxyManager.DTOs;
using RouterProxyManager.Exceptions;
using RouterProxyManager.Models;
using RouterProxyManager.Services;
using System.Diagnostics;
using Route = RouterProxyManager.Data.Route;

namespace RouterProxyManager.Managers
{
    public interface IRouterManager
    {
        Task<Result<RouteDTO>> ActivateOrDeactivateAsync(long id, bool isActive);
        Task<Result<RouteDTO>> CreateAsync(long clusterId, string routeName, string authorizationPolicy, string corsPolicy, string? match, string? pathRemovePrefix);
        Task<Pageable<RouteDTO>> FilterAsync(string? query, int pageNumber, int pageSize);
        Task<Result<RouteDTO>> GetByIdAsync(long id);
        Task<Result<RouteDTO>> UpdateAsync(long id, long clusterId, string routeName, string authorizationPolicy, string corsPolicy, string? match, string? pathRemovePrefix);
    }

    public class RouterManager(IRepository<Route> routeRepository,
        IRepository<Cluster> clusterRepository, 
        ILogger<RouterManager> logger,
        ICurrentUserContextService currentUserContextService,
        IAuditService auditService,
        ICustomTelemetryService telemetryService) : IRouterManager
    {
        public async Task<Result<RouteDTO>> ActivateOrDeactivateAsync(long id, bool isActive)
        {
            var route = await routeRepository.GetByIdAsync(id);
            if(route == null)
            {
                logger.LogError("Route with id {id} not found.", id);
                return Result<RouteDTO>.Fail(RouterError.NotFound);
            }

            var oldValue = route.ToModel();
            route.UpdateStatus(isActive, currentUserContextService.GetUserName());

            var result = await routeRepository.UpdateAsync(route);

            if (!result)
            {
                logger.LogError("Failed to update route with id {id}.", id);
                return Result<RouteDTO>.Fail(RouterError.UpdateFailed);
            }

            await auditService.LogAsync("Route", id, isActive ? "Activate" : "Deactivate", oldValue, route.ToModel());
            return Result<RouteDTO>.Success(route.ToModel(), "Route status updated successfully.");
        }

        public async Task<Result<RouteDTO>> CreateAsync(long clusterId, string routeName, string authorizationPolicy, string corsPolicy, string? match, string? pathRemovePrefix)
        {
            var cluster = await clusterRepository.GetByIdAsync(clusterId);
            if (cluster == null)
            {
                logger.LogError("Cluster with id {clusterId} not found.",clusterId);
                return Result<RouteDTO>.Fail(ClusterError.NotFound);
            }

            var existingRoute = await routeRepository.GetSingleAsync(x => x.Where(a=> a.RouteName == routeName && a.ClusterId == clusterId));
            if(existingRoute != null)
            {
                logger.LogError("Route with name {routeName} already exists in cluster {clusterId}.", routeName, clusterId);
                return Result<RouteDTO>.Fail(RouterError.AlreadyExists);
            }

            var newRoute = Route.Create(routeName, authorizationPolicy, corsPolicy, match, clusterId, currentUserContextService.GetUserName(), pathRemovePrefix);

            var result = await routeRepository.AddAsync(newRoute);
            if (result == null)
            {
                logger.LogError("Failed to create route with name {routeName}.", routeName);
                return Result<RouteDTO>.Fail(RouterError.CreateFailed);
            }
            logger.LogInformation("Route with name {routeName} created successfully.", routeName);
            await auditService.LogAsync("Route", result.Id, "Create", null, result.ToModel());
            
            // Track telemetry
            telemetryService.TrackRouteCreated(result.Id, routeName, clusterId.ToString());
            
            return Result<RouteDTO>.Success(result.ToModel(), "Route created successfully.");
        }

        public async Task<Pageable<RouteDTO>> FilterAsync(string? filter, int pageNumber, int pageSize)
        {
            var startedAt = DateTimeOffset.UtcNow;
            var totalStopwatch = Stopwatch.StartNew();
            var databaseStopwatch = Stopwatch.StartNew();

            try
            {
                var result = await routeRepository.GetAllAsync(query =>
                {
                    if (!string.IsNullOrEmpty(filter))
                    {
                        query = query.Where(x =>
                            x.RouteName.Contains(filter) ||
                            x.AuthorizationPolicy.Contains(filter) ||
                            x.Match!.Contains(filter) ||
                            x.CorsPolicy.Contains(filter));
                    }
                    return query.Include(x => x.Cluster);
                }, pageNumber, pageSize);

                databaseStopwatch.Stop();
                telemetryService.TrackDependency("Database", "Routers.Filter.Query", startedAt, databaseStopwatch.Elapsed, true);

                var mappingStopwatch = Stopwatch.StartNew();
                var mappedData = result.Data.Select(x => x.ToModel()).ToList();
                mappingStopwatch.Stop();
                totalStopwatch.Stop();

                var metricProperties = new Dictionary<string, string>
                {
                    ["PageNumber"] = pageNumber.ToString(),
                    ["PageSize"] = pageSize.ToString(),
                    ["HasQuery"] = (!string.IsNullOrWhiteSpace(filter)).ToString()
                };

                telemetryService.TrackMetric("Routers.Filter.TotalDurationMs", totalStopwatch.Elapsed.TotalMilliseconds, metricProperties);
                telemetryService.TrackMetric("Routers.Filter.DatabaseDurationMs", databaseStopwatch.Elapsed.TotalMilliseconds, metricProperties);
                telemetryService.TrackMetric("Routers.Filter.MappingDurationMs", mappingStopwatch.Elapsed.TotalMilliseconds, metricProperties);

                return Pageable<RouteDTO>.Create(
                    mappedData,
                    result.TotalItems,
                    pageNumber,
                    pageSize
                );
            }
            catch
            {
                databaseStopwatch.Stop();
                totalStopwatch.Stop();
                telemetryService.TrackDependency("Database", "Routers.Filter.Query", startedAt, databaseStopwatch.Elapsed, false);
                throw;
            }
        }

        public async Task<Result<RouteDTO>> GetByIdAsync(long id)
        {
            var route = await routeRepository.GetByIdAsync(id);
            if (route != null) return Result<RouteDTO>.Success(route.ToModel(), "Route retrieved successfully.");
            logger.LogError("Route with id {id} not found.", id);
            return Result<RouteDTO>.Fail(RouterError.NotFound);

        }

        public async Task<Result<RouteDTO>> UpdateAsync(long id, long clusterId, string routeName, string authorizationPolicy, string corsPolicy, string? match, string? pathRemovePrefix)
        {
            var route = await routeRepository.GetByIdAsync(id);
            if(route == null)
            {
                logger.LogError("Route with id {id} not found.", id);
                return Result<RouteDTO>.Fail(RouterError.NotFound);
            }

            var cluster = await clusterRepository.GetByIdAsync(clusterId);
            if (cluster == null)
            {
                logger.LogError("Cluster with id {clusterId} not found.", clusterId);
                return Result<RouteDTO>.Fail(ClusterError.NotFound);
            }

            var oldValue = route.ToModel();
            route.Update(clusterId, routeName, authorizationPolicy, corsPolicy, match, currentUserContextService.GetUserName(), pathRemovePrefix);
            var result = await routeRepository.UpdateAsync(route);

            if (!result)
            {
                logger.LogError("Failed to update route with route {routeName}.", routeName);
                return Result<RouteDTO>.Fail(RouterError.UpdateFailed);
            }
            logger.LogInformation("Route with route {routeName} updated successfully.", routeName);
            await auditService.LogAsync("Route", id, "Update", oldValue, route.ToModel());
            
            // Track telemetry
            telemetryService.TrackRouteUpdated(id, routeName);
            
            return Result<RouteDTO>.Success(route.ToModel(), "Route updated successfully.");
        }
    }
}
