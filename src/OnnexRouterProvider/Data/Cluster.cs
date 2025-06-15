
using OnnexRouterProvider.DTOs;
using Yarp.ReverseProxy.Configuration;

namespace OnnexRouterProvider.Data
{
    public class Cluster : Entity<long>
    {
        public string ClusterName { get; set; } = string.Empty;
        public LoadBalancingEnum? LoadBalancingPolicy { get; set; } = LoadBalancingEnum.RoundRobin;
        public List<ClusterDestination> Destinations { get; set; } = [];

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
            return new ClusterConfig
            {
                ClusterId = this.Id.ToString(),
                LoadBalancingPolicy = this.LoadBalancingPolicy.ToString(),
                Destinations = this.Destinations .ToDictionary(_=>_.Id.ToString(), _ => _.ToDestinationConfig())
            };
        }
    }
}
