using Moq;
using RouterProxyManager.Data.Repositories;
using RouterProxyManager.Managers;
using RouterProxyManager.Services;
using Xunit;
using FluentAssertions;
using Microsoft.Extensions.Logging;
using RouterProxyManager.Data;
using RouterProxyManager.Exceptions;
using Microsoft.Extensions.DependencyInjection;
using RouterProxyManager.Tests.Infrastructure;
using System.Linq.Expressions;
using Yarp.ReverseProxy.Configuration;

namespace RouterProxyManager.Tests.Managers;

public class ReverseProxyConfigProviderManagerTests
{
    private readonly Mock<IServiceProvider> _serviceProviderMock;
    private readonly Mock<IRepository<Route>> _routeRepositoryMock;
    private readonly Mock<ILogger<ReverseProxyConfigProviderManager>> _loggerMock;
    private readonly Mock<IAuditService> _auditServiceMock;
    private readonly Mock<ICustomTelemetryService> _telemetryServiceMock;
    private readonly InMemoryConfigProvider _inMemoryConfigProvider;
    private readonly ReverseProxyConfigProviderManager _manager;

    public ReverseProxyConfigProviderManagerTests()
    {
        _serviceProviderMock = new Mock<IServiceProvider>();
        _routeRepositoryMock = new Mock<IRepository<Route>>();
        _loggerMock = new Mock<ILogger<ReverseProxyConfigProviderManager>>();
        _auditServiceMock = new Mock<IAuditService>();
        _telemetryServiceMock = new Mock<ICustomTelemetryService>();
        _inMemoryConfigProvider = new InMemoryConfigProvider([], []);

        _serviceProviderMock.Setup(sp => sp.GetService(typeof(InMemoryConfigProvider))).Returns(_inMemoryConfigProvider);

        _auditServiceMock.Setup(a => a.LogAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>())).Returns(Task.CompletedTask);

        _manager = new ReverseProxyConfigProviderManager(
            _serviceProviderMock.Object,
            _routeRepositoryMock.Object,
            _loggerMock.Object,
            _auditServiceMock.Object,
            _telemetryServiceMock.Object);
    }

    private void SetupRouteQuery(List<Route> routes)
    {
        _routeRepositoryMock.Setup(r => r.Query(It.IsAny<Func<IQueryable<Route>, IQueryable<Route>>>(), It.IsAny<string[]>()))
            .Returns((Func<IQueryable<Route>, IQueryable<Route>>? filter, string[] includes) =>
            {
                IQueryable<Route> queryable = new TestAsyncEnumerable<Route>(routes);
                return filter != null ? filter(queryable) : queryable;
            });

        _routeRepositoryMock.Setup(r => r.Query(It.IsAny<Func<IQueryable<Route>, IQueryable<Route>>>(), It.IsAny<Expression<Func<Route, object>>[]>()))
            .Returns((Func<IQueryable<Route>, IQueryable<Route>>? filter, Expression<Func<Route, object>>[] includes) =>
            {
                IQueryable<Route> queryable = new TestAsyncEnumerable<Route>(routes);
                return filter != null ? filter(queryable) : queryable;
            });
    }

    [Fact]
    public async Task FetchActiveProxyConfigurationAsync_ReturnsRoutesAndClusters()
    {
        // Arrange
        var routes = new List<Route>
        {
            new Route
            {
                Id = 1,
                RouteName = "test",
                IsActive = true,
                ClusterId = 1,
                Cluster = new Cluster
                {
                    Id = 1,
                    ClusterName = "cluster1",
                    Destinations = [new ClusterDestination { Id = 1, Address = "http://localhost:8080" }]
                }
            }
        };
        SetupRouteQuery(routes);

        // Act
        var result = await _manager.FetchActiveProxyConfigurationAsync();

        // Assert
        result.routeConfig.Should().HaveCount(1);
        result.clusterConfig.Should().HaveCount(1);
        result.routeConfig[0].RouteId.Should().Be("1");
        result.clusterConfig[0].Destinations.Should().ContainKey("1");
    }

    [Fact]
    public async Task ReloadProxyConfigurationAsync_WithRoutesAndClusters_Succeeds()
    {
        // Arrange
        var routes = new List<Route>
        {
            new Route { Id = 1, RouteName = "test", IsActive = true, ClusterId = 1, Cluster = new Cluster { Id = 1, ClusterName = "cluster1", Destinations = [new ClusterDestination { Id = 1, Address = "http://localhost:8080" }] } }
        };
        SetupRouteQuery(routes);

        // Act
        var result = await _manager.ReloadProxyConfigurationAsync();

        // Assert
        result.IsSuccess.Should().BeTrue();
        _auditServiceMock.Verify(a => a.LogAsync(It.IsAny<string>(), It.IsAny<long>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Once);
    }

    [Fact]
    public async Task ReloadProxyConfigurationAsync_NoRoutes_Succeeds()
    {
        // Arrange
        var routes = new List<Route>();
        SetupRouteQuery(routes);

        // Act
        var result = await _manager.ReloadProxyConfigurationAsync();

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task ReloadProxyConfigurationAsync_NoClusters_Succeeds()
    {
        // Arrange
        var routes = new List<Route>
        {
            new Route { Id = 1, RouteName = "test", IsActive = true, ClusterId = 1, Cluster = null }
        };
        SetupRouteQuery(routes);

        // Act
        var result = await _manager.ReloadProxyConfigurationAsync();

        // Assert
        result.IsSuccess.Should().BeTrue();
    }

    [Fact]
    public async Task ReloadProxyConfigurationAsync_Exception_Fails()
    {
        // Arrange
        _routeRepositoryMock.Setup(r => r.Query(It.IsAny<Func<IQueryable<Route>, IQueryable<Route>>>(), It.IsAny<string[]>()))
            .Throws(new Exception("Test exception"));

        _routeRepositoryMock.Setup(r => r.Query(It.IsAny<Func<IQueryable<Route>, IQueryable<Route>>>(), It.IsAny<Expression<Func<Route, object>>[]>()))
            .Throws(new Exception("Test exception"));

        // Act
        var result = await _manager.ReloadProxyConfigurationAsync();

        // Assert
        result.IsSuccess.Should().BeFalse();
        result.Error.Should().Be(RouteConfigProviderManagerError.RouteMemoryUpdateFailed);
    }
}
