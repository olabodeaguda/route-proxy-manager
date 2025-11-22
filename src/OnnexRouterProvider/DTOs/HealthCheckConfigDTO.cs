namespace OnnexRouterProvider.DTOs
{
    public class HealthCheckConfigDTO : BaseDTO<long>
    {
        public long ClusterId { get; set; }
        public bool EnableActiveHealthChecks { get; set; }
        public string? ActiveHealthCheckPath { get; set; }
        public int ActiveHealthCheckIntervalSeconds { get; set; }
        public int ActiveHealthCheckTimeoutSeconds { get; set; }
        public bool EnablePassiveHealthChecks { get; set; }
        public int PassiveHealthCheckUnhealthyThreshold { get; set; }
        public int PassiveHealthCheckWindowSeconds { get; set; }
    }
}
