using OnnexRouterProvider.DTOs;

namespace OnnexRouterProvider.Data
{
    public class HealthCheckConfig : Entity<long>
    {
        public long ClusterId { get; set; }
        public Cluster? Cluster { get; set; }

        // Active Health Check Settings
        public bool EnableActiveHealthChecks { get; set; } = false;
        public string? ActiveHealthCheckPath { get; set; } = "/health";
        public int ActiveHealthCheckIntervalSeconds { get; set; } = 10;
        public int ActiveHealthCheckTimeoutSeconds { get; set; } = 10;

        // Passive Health Check Settings
        public bool EnablePassiveHealthChecks { get; set; } = false;
        public int PassiveHealthCheckUnhealthyThreshold { get; set; } = 3;
        public int PassiveHealthCheckWindowSeconds { get; set; } = 60;

        public static HealthCheckConfig Create(long clusterId, bool enableActive, string? activePath, int activeInterval, int activeTimeout, bool enablePassive, int passiveThreshold, int passiveWindow, string createdBy)
        {
            return new HealthCheckConfig
            {
                ClusterId = clusterId,
                EnableActiveHealthChecks = enableActive,
                ActiveHealthCheckPath = activePath,
                ActiveHealthCheckIntervalSeconds = activeInterval,
                ActiveHealthCheckTimeoutSeconds = activeTimeout,
                EnablePassiveHealthChecks = enablePassive,
                PassiveHealthCheckUnhealthyThreshold = passiveThreshold,
                PassiveHealthCheckWindowSeconds = passiveWindow,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = createdBy,
                IsActive = true
            };
        }

        public void Update(bool enableActive, string? activePath, int activeInterval, int activeTimeout, bool enablePassive, int passiveThreshold, int passiveWindow, string updatedBy)
        {
            EnableActiveHealthChecks = enableActive;
            ActiveHealthCheckPath = activePath;
            ActiveHealthCheckIntervalSeconds = activeInterval;
            ActiveHealthCheckTimeoutSeconds = activeTimeout;
            EnablePassiveHealthChecks = enablePassive;
            PassiveHealthCheckUnhealthyThreshold = passiveThreshold;
            PassiveHealthCheckWindowSeconds = passiveWindow;
            UpdatedDate = DateTime.UtcNow;
            UpdatedBy = updatedBy;
        }

        public HealthCheckConfigDTO ToModel()
        {
            return new HealthCheckConfigDTO
            {
                Id = this.Id,
                ClusterId = this.ClusterId,
                EnableActiveHealthChecks = this.EnableActiveHealthChecks,
                ActiveHealthCheckPath = this.ActiveHealthCheckPath,
                ActiveHealthCheckIntervalSeconds = this.ActiveHealthCheckIntervalSeconds,
                ActiveHealthCheckTimeoutSeconds = this.ActiveHealthCheckTimeoutSeconds,
                EnablePassiveHealthChecks = this.EnablePassiveHealthChecks,
                PassiveHealthCheckUnhealthyThreshold = this.PassiveHealthCheckUnhealthyThreshold,
                PassiveHealthCheckWindowSeconds = this.PassiveHealthCheckWindowSeconds,
                IsActive = this.IsActive,
                CreatedDate = this.CreatedDate,
                CreatedBy = this.CreatedBy,
                UpdatedDate = this.UpdatedDate,
                UpdatedBy = this.UpdatedBy
            };
        }
    }
}
