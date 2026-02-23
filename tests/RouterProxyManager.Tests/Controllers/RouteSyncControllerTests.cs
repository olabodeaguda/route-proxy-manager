using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Moq;
using RouterProxyManager.Controllers;
using RouterProxyManager.Managers;
using RouterProxyManager.Models;
using Xunit;
using FluentAssertions;
using Microsoft.Extensions.Logging;

namespace RouterProxyManager.Tests.Controllers;

public class RouteSyncControllerTests
{
    private readonly Mock<IReverseProxyConfigProviderManager> _managerMock;
    private readonly Mock<ILogger<RouteSyncController>> _loggerMock;
    private readonly RouteSyncController _controller;

    public RouteSyncControllerTests()
    {
        _managerMock = new Mock<IReverseProxyConfigProviderManager>();
        _loggerMock = new Mock<ILogger<RouteSyncController>>();
        _controller = new RouteSyncController(_managerMock.Object, _loggerMock.Object);
    }

    [Fact]
    public async Task SyncRoutesAsync_Success_ReturnsOk()
    {
        // Arrange
        var result = Result.Success();
        _managerMock.Setup(m => m.ReloadProxyConfigurationAsync()).ReturnsAsync(result);

        // Act
        var response = await _controller.SyncRoutesAsync();

        // Assert
        response.Should().BeOfType<Ok<Result>>();
        var okResult = response as Ok<Result>;
        okResult?.Value.Should().Be(result);
    }

    [Fact]
    public async Task SyncRoutesAsync_Failure_ReturnsBadRequest()
    {
        // Arrange
        var result = Result.Fail(new Error("Test", "Error"));
        _managerMock.Setup(m => m.ReloadProxyConfigurationAsync()).ReturnsAsync(result);

        // Act
        var response = await _controller.SyncRoutesAsync();

        // Assert
        response.Should().BeOfType<JsonHttpResult<Result>>();
        var jsonResult = response as JsonHttpResult<Result>;
        jsonResult?.Value.Should().Be(result);
        jsonResult?.StatusCode.Should().Be(400);
    }
}
