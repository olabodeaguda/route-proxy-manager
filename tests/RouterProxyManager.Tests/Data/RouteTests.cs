using RouterProxyManager.Data;
using Xunit;
using FluentAssertions;
using Yarp.ReverseProxy.Configuration;

namespace RouterProxyManager.Tests.Data;

public class RouteTests
{
    [Fact]
    public void ToRoutConfig_ReturnsCorrectRouteConfig()
    {
        // Arrange
        var route = new Route
        {
            Id = 1,
            RouteName = "testRoute",
            AuthorizationPolicy = "Admin",
            CorsPolicy = "Default",
            Match = "/api/*",
            OutputCachePolicy = "Default",
            RateLimiterPolicy = "Default",
            Timeout = "00:01:00",
            TimeoutPolicy = "Default",
            ClusterId = 1,
            Transforms = new Dictionary<string, string> { { "PathRemovePrefix", "/api" } }
        };

        // Act
        var result = route.ToRoutConfig();

        // Assert
        result.RouteId.Should().Be("1");
        result.ClusterId.Should().Be("1");
        result.AuthorizationPolicy.Should().Be("Admin");
        result.CorsPolicy.Should().Be("Default");
        result.Match.Path.Should().Be("/api/*");
        result.OutputCachePolicy.Should().Be("Default");
        result.RateLimiterPolicy.Should().Be("Default");
        result.TimeoutPolicy.Should().Be("Default");
        result.Transforms.Should().HaveCount(1);
        result.Transforms[0].Should().ContainKey("PathRemovePrefix").WhoseValue.Should().Be("/api");
    }

    [Fact]
    public void Update_WithValidParameters_ShouldUpdateFieldsAndTransforms()
    {
        // Arrange
        var route = new Route
        {
            RouteName = "old",
            AuthorizationPolicy = "Anonymous",
            CorsPolicy = "Default",
            Match = "/old",
            Transforms = new Dictionary<string, string>()
        };

        // Act
        route.Update(2, "new", "Admin", "Custom", "/new", "tester", "/prefix");

        // Assert
        route.ClusterId.Should().Be(2);
        route.RouteName.Should().Be("new");
        route.AuthorizationPolicy.Should().Be("Admin");
        route.CorsPolicy.Should().Be("Custom");
        route.Match.Should().Be("/new");
        route.Transforms.Should().ContainKey(Route.PathRemovePrefix).WhoseValue.Should().Be("/prefix");
        route.UpdatedBy.Should().Be("tester");
        route.UpdatedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Update_WithNullOptionalParameters_ShouldNotOverwriteExistingValues()
    {
        // Arrange
        var route = new Route
        {
            RouteName = "existing",
            AuthorizationPolicy = "Admin",
            CorsPolicy = "Cors",
            Match = "/existing",
            Transforms = new Dictionary<string, string> { { Route.PathRemovePrefix, "/old" } }
        };

        // Act
        route.Update(5, "existing", string.Empty, string.Empty, null, "tester", null);

        // Assert
        route.ClusterId.Should().Be(5);
        route.AuthorizationPolicy.Should().Be("Admin");
        route.CorsPolicy.Should().Be("Cors");
        route.Match.Should().Be("/existing");
        route.Transforms[Route.PathRemovePrefix].Should().Be("/old");
    }

    [Fact]
    public void UpdateStatus_ShouldToggleIsActiveFlag()
    {
        // Arrange
        var route = new Route { IsActive = true };

        // Act
        route.UpdateStatus(false, "tester");

        // Assert
        route.IsActive.Should().BeFalse();
        route.UpdatedBy.Should().Be("tester");
        route.UpdatedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Create_WithPathRemovePrefix_ShouldPopulateDefaults()
    {
        // Act
        var route = Route.Create("route", "Admin", "Cors", "/match", 3, "creator", "/prefix");

        // Assert
        route.RouteName.Should().Be("route");
        route.AuthorizationPolicy.Should().Be("Admin");
        route.CorsPolicy.Should().Be("Cors");
        route.ClusterId.Should().Be(3);
        route.Transforms.Should().ContainKey(Route.PathRemovePrefix).WhoseValue.Should().Be("/prefix");
        route.CreatedBy.Should().Be("creator");
        route.IsActive.Should().BeTrue();
    }

    [Fact]
    public void ToModel_ShouldMapAllFields()
    {
        // Arrange
        var cluster = new Cluster { ClusterName = "cluster1" };
        var route = new Route
        {
            Id = 10,
            RouteName = "route",
            AuthorizationPolicy = "Admin",
            CorsPolicy = "Cors",
            Match = "/path",
            OutputCachePolicy = "cache",
            RateLimiterPolicy = "rate",
            Timeout = "00:00:10",
            TimeoutPolicy = "timeout",
            ClusterId = 4,
            Cluster = cluster,
            IsActive = true,
            Transforms = new Dictionary<string, string> { { Route.PathRemovePrefix, "/prefix" } }
        };

        // Act
        var dto = route.ToModel();

        // Assert
        dto.Id.Should().Be(10);
        dto.RouteName.Should().Be("route");
        dto.AuthorizationPolicy.Should().Be("Admin");
        dto.CorsPolicy.Should().Be("Cors");
        dto.ClusterId.Should().Be("4");
        dto.ClusterName.Should().Be("cluster1");
        dto.PathRemovePrefix.Should().Be("/prefix");
        dto.IsActive.Should().BeTrue();
    }
}
