using OnnexRouterProvider.DTOs;
using Yarp.ReverseProxy.Configuration;

namespace OnnexRouterProvider.Data
{
    public class ClusterDestination : Entity<long>
    {
        public string Address { get; set; } = string.Empty;
        public string? Host { get; set; }
        public string? Health { get; set; }
        public long ClusterId { get; set; }
        public Cluster? Cluster { get; set; }

        public static ClusterDestination Create(string address, string? host, string? health, long clusterId, string createdBy)
        {
            return new ClusterDestination
            {
                Address = address,
                Host = host,
                Health = health,
                ClusterId = clusterId,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = createdBy,
                IsActive = true
            };
        }

        public ClusterDestinationDTO ToModel()
        {
            return new ClusterDestinationDTO
            {
                Address = this.Address,
                Host = this.Host,
                Health = this.Health,
                ClusterId = this.ClusterId,
                Id = this.Id,
                IsActive = this.IsActive,
            };
        }

        public void Update(string address, string? host, string? health, string createdBy)
        {
            Address = address;
            Host = host;
            Health = health;
            UpdatedDate = DateTime.UtcNow;
            UpdatedBy = createdBy;
        }

        public void UpdateStatus(bool isActive, string createdBy)
        {
            IsActive = isActive;
            UpdatedDate = DateTime.UtcNow;
            UpdatedBy = createdBy;
        }

        public DestinationConfig ToDestinationConfig()
        {
            return new DestinationConfig
            {
                Address = this.Address,
                Host = this.Host,
                Health = this.Health
            };
        }
    }
}
