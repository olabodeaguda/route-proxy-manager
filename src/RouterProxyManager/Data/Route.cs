
using RouterProxyManager.DTOs;
using Yarp.ReverseProxy.Configuration;
using System.Text.Json;
using System.ComponentModel.DataAnnotations.Schema;

namespace RouterProxyManager.Data
{
    public class Route : Entity<long>
    {
        public string RouteName { get; set; } = string.Empty;
        public string AuthorizationPolicy { get; set; } = "Anonymous";
        public long? ClusterId { get; set; }
        public string CorsPolicy { get; set; } = "Default";
        public string? Match { get; set; }
        public string? OutputCachePolicy { get; set; }
        public string? RateLimiterPolicy { get; set; } = "Default";
        public string? Timeout { get; set; }
        public string? TimeoutPolicy { get; set; }

        public Cluster? Cluster { get; set; }

        public const string PathRemovePrefix = "PathRemovePrefix";
        public string TransformsJson { get; set; } = "{}";
        private Dictionary<string, string>? _transforms;

        [NotMapped]
        public Dictionary<string, string> Transforms
        {
            get
            {
                if (_transforms != null)
                {
                    return _transforms;
                }

                if (string.IsNullOrWhiteSpace(TransformsJson))
                {
                    _transforms = new Dictionary<string, string>();
                    return _transforms;
                }

                try
                {
                    _transforms = JsonSerializer.Deserialize<Dictionary<string, string>>(TransformsJson) ?? new Dictionary<string, string>();
                }
                catch (JsonException)
                {
                    _transforms = new Dictionary<string, string>();
                }

                return _transforms;
            }
            set
            {
                _transforms = value ?? new Dictionary<string, string>();
                TransformsJson = JsonSerializer.Serialize(_transforms);
            }
        }

        public void Update(long clusterId, string routeName, string authorizationPolicy, string corsPolicy, string? match, string userName, string? pathRemovePrefix)
        {
            ClusterId = clusterId;
            RouteName = routeName;
            if (!string.IsNullOrEmpty(authorizationPolicy))
            {
                AuthorizationPolicy = authorizationPolicy;
            }
            if (!string.IsNullOrEmpty(corsPolicy))
            {
                CorsPolicy = corsPolicy;
            }
            if (!string.IsNullOrEmpty(match))
            {
                Match = match;
            }

            if (!string.IsNullOrEmpty(pathRemovePrefix))
            {
                Transforms[PathRemovePrefix] = pathRemovePrefix;
                SyncTransformsJson();
            }

            UpdatedBy = userName;
            UpdatedDate = DateTime.UtcNow;
        }

        public void UpdateStatus(bool isActive, string updatedBy)
        {
            IsActive = isActive;
            UpdatedBy = updatedBy;
            UpdatedDate = DateTime.UtcNow;
        }

        public RouteDTO ToModel()
        {
            return new RouteDTO
            {
                RouteName = this.RouteName,
                AuthorizationPolicy = this.AuthorizationPolicy,
                ClusterId = this.ClusterId.ToString(),
                CorsPolicy = this.CorsPolicy,
                Match = this.Match,
                OutputCachePolicy = this.OutputCachePolicy,
                RateLimiterPolicy = this.RateLimiterPolicy,
                Timeout = this.Timeout,
                TimeoutPolicy = this.TimeoutPolicy,
                ClusterName = this.Cluster?.ClusterName,
                PathRemovePrefix = this.Transforms.ContainsKey(PathRemovePrefix) ? this.Transforms[PathRemovePrefix] : null,
                Id = this.Id,
                IsActive = this.IsActive
            };
        }

        public static Route Create(string routeName, string authorizationPolicy, string corsPolicy, string? match, long clusterId, string createdBy, string? pathRemovePrefix)
        {
            var route = new Route
            {
                RouteName = routeName,
                AuthorizationPolicy = authorizationPolicy,
                CorsPolicy = corsPolicy,
                Match = match,
                ClusterId = clusterId,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = createdBy,
                IsActive = true
            };

            if (!string.IsNullOrEmpty(pathRemovePrefix))
            {
                route.Transforms.Add(PathRemovePrefix, pathRemovePrefix);
                route.SyncTransformsJson();
            }

            return route;
        }

        public RouteConfig ToRoutConfig()
        {
            return new RouteConfig
            {
                RouteId = this.Id.ToString(),
                ClusterId = this.ClusterId?.ToString(),
                AuthorizationPolicy = this.AuthorizationPolicy,
                CorsPolicy = this.CorsPolicy,
                Match = new RouteMatch
                {
                    Path = this.Match,
                    Hosts = new List<string>(),
                    Methods = new List<string>(),
                    Headers = new List<RouteHeader>(),
                },
                OutputCachePolicy = this.OutputCachePolicy,
                RateLimiterPolicy = this.RateLimiterPolicy,
                TimeoutPolicy = this.TimeoutPolicy,
                Transforms = new List<Dictionary<string, string>> { this.Transforms }
            };
        }

        private void SyncTransformsJson()
        {
            TransformsJson = JsonSerializer.Serialize(Transforms);
        }
    }
}
