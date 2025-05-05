using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnnexRouterProvider.DTOs;
using OnnexRouterProvider.Managers;
using OnnexRouterProvider.Models;
using OnnexRouterProvider.Models.Requests;

namespace OnnexRouterProvider.Controllers
{
    [Tags("Cluster Destinations")]
    [Route("api/clusters")]
    [ApiController]
    [Authorize(Policy = Constants.PolicyAdmin)]
    public class ClusterDestinationController(IClustersDestinationManager _clustersDestinationManager) : ControllerBase
    {
        [HttpGet("{clusterId}/destinations")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<List<ClusterDestinationDTO>>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> GetByClusterId(long clusterId)
        {
            var result = await _clustersDestinationManager.GetByClusterIdAsync(clusterId);

            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPost("{clusterId}/destination")]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Result<ClusterDestinationDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> AddDestinationAsync([FromRoute] long clusterId, [FromBody] ClusterDestinationInput model)
        {
            var result = await _clustersDestinationManager.CreateDestinationAsync(clusterId, model.Address, model.Host, model.Health);

            return result.IsSuccess
                ? Results.Created("", result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("destination/{Id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDestinationDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> UpdateDestinationAsync([FromRoute] long Id, [FromBody] ClusterDestinationInput model)
        {
            var result = await _clustersDestinationManager.UpdateDestinationAsync(Id, model.Address, model.Host, model.Health);

            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("destination/{Id}/activate")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDestinationDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> ActivateDestinationAsync([FromRoute] long Id)
        {
            var result = await _clustersDestinationManager.ActivateOrDeactivateAsync(Id, true);

            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("destination/{Id}/deactivate")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDestinationDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> DeactivateDestinationAsync([FromRoute] long Id)
        {
            var result = await _clustersDestinationManager.ActivateOrDeactivateAsync(Id, false);

            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }
    }
}
