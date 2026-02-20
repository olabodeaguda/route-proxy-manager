using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RouterProxyManager.DTOs;
using RouterProxyManager.Managers;
using RouterProxyManager.Models;
using RouterProxyManager.Models.Requests;

namespace RouterProxyManager.Controllers
{
    [Tags("Cluster Destinations")]
    [Route("api/clusters")]
    [ApiController]
    [Authorize(Policy = Constants.PolicyAdmin)]
    public class ClusterDestinationController(IClustersDestinationManager clustersDestinationManager) : ControllerBase
    {
        [HttpGet("{clusterId:long}/destinations")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<List<ClusterDestinationDTO>>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> GetByClusterId(long clusterId)
        {
            var result = await clustersDestinationManager.GetByClusterIdAsync(clusterId);

            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPost("{clusterId:long}/destination")]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Result<ClusterDestinationDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> AddDestinationAsync([FromRoute] long clusterId, [FromBody] ClusterDestinationInput model)
        {
            var result = await clustersDestinationManager.CreateDestinationAsync(clusterId, model.Address, model.Host, model.Health);

            return result.IsSuccess
                ? Results.Created("", result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("destination/{id:long}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDestinationDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> UpdateDestinationAsync([FromRoute] long id, [FromBody] ClusterDestinationInput model)
        {
            var result = await clustersDestinationManager.UpdateDestinationAsync(id, model.Address, model.Host, model.Health);

            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("destination/{id:long}/activate")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDestinationDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> ActivateDestinationAsync([FromRoute] long id)
        {
            var result = await clustersDestinationManager.ActivateOrDeactivateAsync(id, true);

            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("destination/{id:long}/deactivate")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDestinationDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> DeactivateDestinationAsync([FromRoute] long id)
        {
            var result = await clustersDestinationManager.ActivateOrDeactivateAsync(id, false);

            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }
    }
}
