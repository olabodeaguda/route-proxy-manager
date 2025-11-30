using RouterProxyManager.Data;
using Xunit;
using FluentAssertions;
using Yarp.ReverseProxy.Configuration;

namespace RouterProxyManager.Tests.Data;

public class ClusterTests
{
    [Fact]
    public void ToClusterConfig_ReturnsCorrectClusterConfig()
    {
        // Arrange
        var cluster = new Cluster
        {
            Id = 1,
            ClusterName = "testCluster",
            LoadBalancingPolicy = LoadBalancingEnum.RoundRobin,
            Destinations = new List<ClusterDestination>
            {
                new ClusterDestination { Id = 1, Address = "http://localhost:5000" }
            }
        };

        // Act
        var result = cluster.ToClusterConfig();

        // Assert
        result.ClusterId.Should().Be("1");
        result.LoadBalancingPolicy.Should().Be("RoundRobin");
        result.Destinations.Should().HaveCount(1);
        result.Destinations["1"].Address.Should().Be("http://localhost:5000");
    }

    [Fact]
    public void Create_ReturnsNewCluster()
    {
        // Act
        var cluster = Cluster.Create("test", LoadBalancingEnum.LeastRequests, "user");

        // Assert
        cluster.ClusterName.Should().Be("test");
        cluster.LoadBalancingPolicy.Should().Be(LoadBalancingEnum.LeastRequests);
        cluster.CreatedBy.Should().Be("user");
        cluster.IsActive.Should().BeTrue();
    }

    [Fact]
    public void UpdateStatus_UpdatesFields()
    {
        // Arrange
        var cluster = new Cluster();

        // Act
        cluster.UpdateStatus(false, "updater");

        // Assert
        cluster.IsActive.Should().BeFalse();
        cluster.UpdatedBy.Should().Be("updater");
        cluster.UpdatedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void Update_UpdatesFields()
    {
        // Arrange
        var cluster = new Cluster();

        // Act
        cluster.Update("newName", LoadBalancingEnum.PowerOfTwoChoices, "updater");

        // Assert
        cluster.ClusterName.Should().Be("newName");
        cluster.LoadBalancingPolicy.Should().Be(LoadBalancingEnum.PowerOfTwoChoices);
        cluster.UpdatedBy.Should().Be("updater");
        cluster.UpdatedDate.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
    }

    [Fact]
    public void ToModel_ReturnsCorrectDTO()
    {
        // Arrange
        var cluster = new Cluster
        {
            Id = 1,
            ClusterName = "test",
            LoadBalancingPolicy = LoadBalancingEnum.RoundRobin,
            Destinations = new List<ClusterDestination>(),
            IsActive = true,
            CreatedDate = DateTime.UtcNow.AddDays(-1),
            CreatedBy = "creator",
            UpdatedDate = DateTime.UtcNow,
            UpdatedBy = "updater"
        };

        // Act
        var dto = cluster.ToModel();

        // Assert
        dto.Id.Should().Be(1);
        dto.ClusterName.Should().Be("test");
        dto.LoadBalancingPolicy.Should().Be("RoundRobin");
        dto.IsActive.Should().BeTrue();
        dto.CreatedBy.Should().Be("creator");
        dto.UpdatedBy.Should().Be("updater");
    }
}