
using OnnexRouterProvider.DTOs;
using Yarp.ReverseProxy.Configuration;

namespace OnnexRouterProvider.Data
{
    public class Cluster : Entity<long>
    {
        public string ClusterName { get; set; } = string.Empty;
        public LoadBalancingEnum? LoadBalancingPolicy { get; set; } = LoadBalancingEnum.RoundRobin;
        public List<ClusterDestination> Destinations { get; set; } = [];
        public HealthCheckConfig? HealthCheckConfig { get; set; }

        public void UpdateStatus(bool updateStatus, string updatedBy)
        {
            IsActive = updateStatus;
            UpdatedDate = DateTime.UtcNow;
            UpdatedBy = updatedBy;
        }

        public ClusterDTO ToModel()
        {
            return new ClusterDTO
            {
                ClusterName = this.ClusterName,
                LoadBalancingPolicy = this.LoadBalancingPolicy.ToString(),
                Destinations = this.Destinations.Select(d => d.ToModel()).ToList(),
                Id = this.Id,
                IsActive = this.IsActive,
                CreatedDate = this.CreatedDate,
                CreatedBy = this.CreatedBy,
                UpdatedDate = this.UpdatedDate,
                UpdatedBy = this.UpdatedBy
            };
        }

        public static Cluster Create(string name, LoadBalancingEnum? loadBalancingType, string createdBy)
        {
            return new Cluster
            {
                ClusterName = name,
                LoadBalancingPolicy = loadBalancingType ?? LoadBalancingEnum.RoundRobin,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = createdBy,
                IsActive = true
            };
        }

        public void Update(string name, LoadBalancingEnum loadBalancingType, string createdBy)
        {
            ClusterName = name;
            LoadBalancingPolicy = loadBalancingType;
            UpdatedDate = DateTime.UtcNow;
            UpdatedBy = createdBy;
        }

        public ClusterConfig ToClusterConfig()
        {
            var config = new ClusterConfig
            {
                ClusterId = this.Id.ToString(),
                LoadBalancingPolicy = this.LoadBalancingPolicy.ToString(),
                Destinations = this.Destinations.ToDictionary(_ => _.Id.ToString(), _ => _.ToDestinationConfig()),
                HealthCheck = BuildHealthCheckConfig()
            };

            return config;
        }

        private Yarp.ReverseProxy.Configuration.HealthCheckConfig? BuildHealthCheckConfig()
        {
            if (this.HealthCheckConfig == null)
                return null;

            var healthCheck = new Yarp.ReverseProxy.Configuration.HealthCheckConfig();

            if (this.HealthCheckConfig.EnableActiveHealthChecks)
            {
                healthCheck = healthCheck with
                {
                    Active = new ActiveHealthCheckConfig
                    {
                        Enabled = true,
                        Interval = TimeSpan.FromSeconds(this.HealthCheckConfig.ActiveHealthCheckIntervalSeconds),
                        Timeout = TimeSpan.FromSeconds(this.HealthCheckConfig.ActiveHealthCheckTimeoutSeconds),
                        Policy = "ConsecutiveFailures",
                        Path = this.HealthCheckConfig.ActiveHealthCheckPath
                    }
                };
            }

            if (this.HealthCheckConfig.EnablePassiveHealthChecks)
            {
                healthCheck = healthCheck with
                {
                    Passive = new PassiveHealthCheckConfig
                    {
                        Enabled = true,
                        Policy = "TransportFailureRate",
                        ReactivationPeriod = TimeSpan.FromSeconds(this.HealthCheckConfig.PassiveHealthCheckWindowSeconds)
                    }
                };
            }

            return healthCheck;
        }
    }
}
