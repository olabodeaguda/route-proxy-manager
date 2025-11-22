using System.ComponentModel.DataAnnotations;

namespace OnnexRouterProvider.Models.Requests
{
    public class HealthCheckConfigInput
    {
        [Required]
        public long ClusterId { get; set; }

        public bool EnableActiveHealthChecks { get; set; } = false;
        
        public string? ActiveHealthCheckPath { get; set; } = "/health";
        
        [Range(1, 3600)]
        public int ActiveHealthCheckIntervalSeconds { get; set; } = 10;
        
        [Range(1, 300)]
        public int ActiveHealthCheckTimeoutSeconds { get; set; } = 10;

        public bool EnablePassiveHealthChecks { get; set; } = false;
        
        [Range(1, 100)]
        public int PassiveHealthCheckUnhealthyThreshold { get; set; } = 3;
        
        [Range(10, 3600)]
        public int PassiveHealthCheckWindowSeconds { get; set; } = 60;
    }
}
