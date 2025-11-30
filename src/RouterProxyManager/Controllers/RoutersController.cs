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
    public class RoutersController(IRouterManager routerManager) : ControllerBase
    {
        [HttpGet("{id:long}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<RouteDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> GetById(long id)
        {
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
            if (id < 0)
                return Results.BadRequest(Result.Fail(ValidationError.Create("Id is required")));

            var result = await routerManager.ActivateOrDeactivateAsync(id, false);
            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }
    }
}
