using Microsoft.ApplicationInsights;
using Microsoft.ApplicationInsights.DataContracts;

namespace RouterProxyManager.Services
{
    public interface ICustomTelemetryService
    {
        void TrackRouteCreated(long routeId, string routeName, string clusterId);
        void TrackRouteUpdated(long routeId, string routeName);
        void TrackRouteDeleted(long routeId);
        void TrackClusterCreated(long clusterId, string clusterName, string loadBalancingPolicy);
        void TrackClusterUpdated(long clusterId, string clusterName);
        void TrackClusterDeleted(long clusterId);
        void TrackDestinationCreated(long destinationId, string address, long clusterId);
        void TrackDestinationUpdated(long destinationId);
        void TrackConfigurationReloaded(int routeCount, int clusterCount);
        void TrackMetric(string metricName, double value, IDictionary<string, string>? properties = null);
        void TrackDependency(string dependencyType, string name, DateTimeOffset startTime, TimeSpan duration, bool success);
    }

    public class CustomTelemetryService : ICustomTelemetryService
    {
        private readonly TelemetryClient _telemetryClient;
        private readonly ILogger<CustomTelemetryService> _logger;
        private readonly ICurrentUserContextService _currentUserService;

        public CustomTelemetryService(
            TelemetryClient telemetryClient, 
            ILogger<CustomTelemetryService> logger,
            ICurrentUserContextService currentUserService)
        {
            _telemetryClient = telemetryClient;
            _logger = logger;
            _currentUserService = currentUserService;
        }

        public void TrackRouteCreated(long routeId, string routeName, string clusterId)
        {
            var properties = GetBaseProperties();
            properties["RouteId"] = routeId.ToString();
            properties["RouteName"] = routeName;
            properties["ClusterId"] = clusterId;

            _telemetryClient.TrackEvent("RouteCreated", properties);
            TrackMetric("Routes.Created", 1, properties);
            
            _logger.LogInformation("Telemetry: Route created - {RouteId} ({RouteName})", routeId, routeName);
        }

        public void TrackRouteUpdated(long routeId, string routeName)
        {
            var properties = GetBaseProperties();
            properties["RouteId"] = routeId.ToString();
            properties["RouteName"] = routeName;

            _telemetryClient.TrackEvent("RouteUpdated", properties);
            TrackMetric("Routes.Updated", 1, properties);
        }

        public void TrackRouteDeleted(long routeId)
        {
            var properties = GetBaseProperties();
            properties["RouteId"] = routeId.ToString();

            _telemetryClient.TrackEvent("RouteDeleted", properties);
            TrackMetric("Routes.Deleted", 1, properties);
        }

        public void TrackClusterCreated(long clusterId, string clusterName, string loadBalancingPolicy)
        {
            var properties = GetBaseProperties();
            properties["ClusterId"] = clusterId.ToString();
            properties["ClusterName"] = clusterName;
            properties["LoadBalancingPolicy"] = loadBalancingPolicy;

            _telemetryClient.TrackEvent("ClusterCreated", properties);
            TrackMetric("Clusters.Created", 1, properties);
            
            _logger.LogInformation("Telemetry: Cluster created - {ClusterId} ({ClusterName})", clusterId, clusterName);
        }

        public void TrackClusterUpdated(long clusterId, string clusterName)
        {
            var properties = GetBaseProperties();
            properties["ClusterId"] = clusterId.ToString();
            properties["ClusterName"] = clusterName;

            _telemetryClient.TrackEvent("ClusterUpdated", properties);
            TrackMetric("Clusters.Updated", 1, properties);
        }

        public void TrackClusterDeleted(long clusterId)
        {
            var properties = GetBaseProperties();
            properties["ClusterId"] = clusterId.ToString();

            _telemetryClient.TrackEvent("ClusterDeleted", properties);
            TrackMetric("Clusters.Deleted", 1, properties);
        }

        public void TrackDestinationCreated(long destinationId, string address, long clusterId)
        {
            var properties = GetBaseProperties();
            properties["DestinationId"] = destinationId.ToString();
            properties["Address"] = address;
            properties["ClusterId"] = clusterId.ToString();

            _telemetryClient.TrackEvent("DestinationCreated", properties);
            TrackMetric("Destinations.Created", 1, properties);
        }

        public void TrackDestinationUpdated(long destinationId)
        {
            var properties = GetBaseProperties();
            properties["DestinationId"] = destinationId.ToString();

            _telemetryClient.TrackEvent("DestinationUpdated", properties);
            TrackMetric("Destinations.Updated", 1, properties);
        }

        public void TrackConfigurationReloaded(int routeCount, int clusterCount)
        {
            var properties = GetBaseProperties();
            properties["RouteCount"] = routeCount.ToString();
            properties["ClusterCount"] = clusterCount.ToString();

            _telemetryClient.TrackEvent("ConfigurationReloaded", properties);
            TrackMetric("Configuration.RouteCount", routeCount, properties);
            TrackMetric("Configuration.ClusterCount", clusterCount, properties);
            
            _logger.LogInformation("Telemetry: Configuration reloaded - {RouteCount} routes, {ClusterCount} clusters", routeCount, clusterCount);
        }

        public void TrackMetric(string metricName, double value, IDictionary<string, string>? properties = null)
        {
            var metricProperties = properties ?? new Dictionary<string, string>();
            
            // Add standard dimensions
            if (!metricProperties.ContainsKey("User"))
                metricProperties["User"] = _currentUserService.GetUserName() ?? "System";
            
            var metric = new MetricTelemetry(metricName, value);
            foreach (var prop in metricProperties)
            {
                metric.Properties[prop.Key] = prop.Value;
            }

            _telemetryClient.TrackMetric(metric);
        }

        public void TrackDependency(string dependencyType, string name, DateTimeOffset startTime, TimeSpan duration, bool success)
        {
            var dependency = new DependencyTelemetry
            {
                Type = dependencyType,
                Name = name,
                Timestamp = startTime,
                Duration = duration,
                Success = success
            };

            _telemetryClient.TrackDependency(dependency);
        }

        private Dictionary<string, string> GetBaseProperties()
        {
            return new Dictionary<string, string>
            {
                ["User"] = _currentUserService.GetUserName() ?? "System",
                ["Timestamp"] = DateTimeOffset.UtcNow.ToString("O")
            };
        }
    }
}
