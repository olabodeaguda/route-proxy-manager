using System.ComponentModel.DataAnnotations;

namespace OnnexRouterProvider.Models.Requests
{
    public class RouteInput
    {
        [Range(1, long.MaxValue, ErrorMessage = "Cluster is required")]
        public long ClusterId { get; set; }
        [Required(ErrorMessage = "Route is required")]
        public string RouteName { get; set; } = string.Empty;
        public string AuthorizationPolicy { get; set; } = "Anonymous";
        public string CorsPolicy { get; set; } = "Default";
        [Required(ErrorMessage = "Match is required")]
        public string? Match { get; set; }

        //public string? OutputCachePolicy { get; set; }
        //public string? RateLimiterPolicy { get; set; } = "Default";
        //public string? Timeout { get; set; }
        //public string? TimeoutPolicy { get; set; }

        public string? PathRemovePrefix { get; set; }
    }
}
