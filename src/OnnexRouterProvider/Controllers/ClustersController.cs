using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnnexRouterProvider.DTOs;
using OnnexRouterProvider.Exceptions;
using OnnexRouterProvider.Managers;
using OnnexRouterProvider.Models;
using OnnexRouterProvider.Models.Requests;

namespace OnnexRouterProvider.Controllers
{
    [Route("api/clusters")]
    [ApiController]
    [Authorize(Policy = Constants.PolicyAdmin)]
    public class ClustersController(IClustersManager clustersManager) : ControllerBase
    {
        [HttpGet("{Id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> GetById(long id)
        {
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
            var result = await clustersManager.CreateAsync(model.Name, model.LoadBalancingType);
            return result.IsSuccess
                ? Results.Created("", result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("{Id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Update(long Id, [FromBody] ClusterInput model)
        {
            var result = await clustersManager.UpdateAsync(Id, model.Name, model.LoadBalancingType!);
            return result.IsSuccess
                ? Results.Ok(result) 
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("{Id}/activate")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Activate(long Id)
        {
            var result = await clustersManager.ActivateOrDeactivateAsync(Id, true);
            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("{Id}/deactivate")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<ClusterDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Deactivate(long Id)
        {
            var result = await clustersManager.ActivateOrDeactivateAsync(Id, false);
            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }
    }
}
