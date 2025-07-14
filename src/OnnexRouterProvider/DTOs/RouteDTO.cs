namespace OnnexRouterProvider.DTOs
{
    public class RouteDTO
    {
        public string RouteName { get; set; } = string.Empty;
        public string AuthorizationPolicy { get; set; } = "Anonymous";
        public string? ClusterId { get; set; }
        public string CorsPolicy { get; set; } = "Default";
        public string? Match { get; set; }
        public string? OutputCachePolicy { get; set; }
        public string? RateLimiterPolicy { get; set; } = "Default";
        public string? Timeout { get; set; }
        public string? TimeoutPolicy { get; set; }

        public string? ClusterName { get; set; }
        public string? PathRemovePrefix { get; set; }
        public long Id { get; set; }
        public bool IsActive { get; set; }
    }
}
