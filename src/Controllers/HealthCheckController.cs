using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RouterProxyManager.DTOs;
using RouterProxyManager.Managers;
using RouterProxyManager.Models;
using RouterProxyManager.Models.Requests;

namespace RouterProxyManager.Controllers
{
    [Route("api/health-checks")]
    [ApiController]
    [Authorize(Policy = Constants.PolicyAdmin)]
    public class HealthCheckController : ControllerBase
    {
        private readonly IHealthCheckManager _healthCheckManager;

        public HealthCheckController(IHealthCheckManager healthCheckManager)
        {
            _healthCheckManager = healthCheckManager;
        }

        [HttpGet("cluster/{clusterId:long}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<HealthCheckConfigDTO>))]
        [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(Result))]
        public async Task<IResult> GetByClusterId(long clusterId)
        {
            var result = await _healthCheckManager.GetByClusterIdAsync(clusterId);
            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<HealthCheckConfigDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> CreateOrUpdate([FromBody] HealthCheckConfigInput model)
        {
            var result = await _healthCheckManager.CreateOrUpdateAsync(
                model.ClusterId,
                model.EnableActiveHealthChecks,
                model.ActiveHealthCheckPath,
                model.ActiveHealthCheckIntervalSeconds,
                model.ActiveHealthCheckTimeoutSeconds,
                model.EnablePassiveHealthChecks,
                model.PassiveHealthCheckUnhealthyThreshold,
                model.PassiveHealthCheckWindowSeconds
            );

            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpDelete("cluster/{clusterId:long}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result))]
        [ProducesResponseType(StatusCodes.Status404NotFound, Type = typeof(Result))]
        public async Task<IResult> Delete(long clusterId)
        {
            var result = await _healthCheckManager.DeleteAsync(clusterId);
            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }
    }
}
