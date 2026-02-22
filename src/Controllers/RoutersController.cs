using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RouterProxyManager.DTOs;
using RouterProxyManager.Exceptions;
using RouterProxyManager.Managers;
using RouterProxyManager.Models;
using RouterProxyManager.Models.Requests;

namespace RouterProxyManager.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = Constants.PolicyAdmin)]
    public class RoutersController(IRouterManager routerManager, ILogger<RoutersController> logger) : ControllerBase
    {
        [HttpGet("{id:long}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<RouteDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> GetById(long id)
        {
            logger.LogInformation("Fetching route by id: {RouteId}", id);
            
            if (id < 0)
                return Results.BadRequest(Result.Fail(ValidationError.Create("Id is required")));
            
            var result = await routerManager.GetByIdAsync(id);

            return result.IsSuccess
                        ? Results.Ok(result)
                            : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpGet("filter")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<Pageable<RouteDTO>>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Filter([FromQuery] RouterFilterInput model)
        {
            logger.LogInformation("Filtering routes with query: {Query}, Page: {PageNumber}, Size: {PageSize}", 
                model.Query, model.PageNumber, model.PageSize);
            
            var result = await routerManager.FilterAsync(model.Query,
                model.PageNumber,
                model.PageSize);

            return Results.Ok(result);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Result<RouteDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Create([FromBody] RouteInput model)
        {
            logger.LogInformation("Creating route: {RouteName} for cluster: {ClusterId}", model.RouteName, model.ClusterId);
            
            var result = await routerManager.CreateAsync(model.ClusterId, model.RouteName, model.AuthorizationPolicy, model.CorsPolicy, model.Match, model.PathRemovePrefix);
           
            return result.IsSuccess
                ? Results.Created("", result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("{id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<RouteDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Update(long id, [FromBody] RouteInput model)
        {
            logger.LogInformation("Updating route: {RouteId} with name: {RouteName}", id, model.RouteName);
            
            if (id < 0)
                return Results.BadRequest(Result.Fail(ValidationError.Create("Id is required")));

            var result = await routerManager.UpdateAsync(id, model.ClusterId, model.RouteName, model.AuthorizationPolicy, model.CorsPolicy, model.Match, model.PathRemovePrefix);

            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("{id:long}/activate")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<RouteDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Activate(long id)
        {
            logger.LogInformation("Activating route: {RouteId}", id);
            
            if (id < 0)
                return Results.BadRequest(Result.Fail(ValidationError.Create("Id is required")));

            var result = await routerManager.ActivateOrDeactivateAsync(id, true);
            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("{Id:long}/deactivate")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<RouteDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Deactivate(long id)
        {
            logger.LogInformation("Deactivating route: {RouteId}", id);
            
            if (id < 0)
                return Results.BadRequest(Result.Fail(ValidationError.Create("Id is required")));

            var result = await routerManager.ActivateOrDeactivateAsync(id, false);
            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }
    }
}
