using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RouterProxyManager.DTOs;
using RouterProxyManager.Managers;
using RouterProxyManager.Models;
using RouterProxyManager.Models.Requests;

namespace RouterProxyManager.Controllers
{
    [Route("api/clusters")]
    [ApiController]
    [Authorize(Policy = Constants.PolicyAdmin)]
    public class ClustersController(IClustersManager clustersManager, ILogger<ClustersController> logger) : ControllerBase
    {
        [HttpGet("{id:long}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> GetById(long id)
        {
            logger.LogInformation("Fetching cluster by id: {ClusterId}", id);
            
            var result = await clustersManager.GetByIdAsync(id);
           
            return result.IsSuccess
            ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpGet]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Filter([FromQuery] ClusterFilterInput model)
        {
            var result = await clustersManager.FilterAsync(model.Query, model.PageNumber, model.PageSize);
            return Results.Ok(result);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Result<ClusterDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Create([FromBody] ClusterInput model)
        {
            logger.LogInformation("Creating cluster: {ClusterName} with load balancing: {LoadBalancingType}", 
                model.Name, model.LoadBalancingType);
            
            var result = await clustersManager.CreateAsync(model.Name, model.LoadBalancingType);
            return result.IsSuccess
                ? Results.Created("", result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("{id:long}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Update(long id, [FromBody] ClusterInput model)
        {
            logger.LogInformation("Updating cluster: {ClusterId} with name: {ClusterName}", id, model.Name);
            
            var result = await clustersManager.UpdateAsync(id, model.Name, model.LoadBalancingType);
            return result.IsSuccess
                ? Results.Ok(result) 
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("{id:long}/activate")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Activate(long id)
        {
            var result = await clustersManager.ActivateOrDeactivateAsync(id, true);
            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("{id:long}/deactivate")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Deactivate(long id)
        {
            var result = await clustersManager.ActivateOrDeactivateAsync(id, false);
            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }
    }
}
