using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using OnnexRouterProvider.DTOs;
using OnnexRouterProvider.Exceptions;
using OnnexRouterProvider.Managers;
using OnnexRouterProvider.Models;
using OnnexRouterProvider.Models.Requests;

namespace OnnexRouterProvider.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = Constants.PolicyAdmin)]
    public class RoutersController(IRouterManager _routerManager) : ControllerBase
    {
        [HttpGet("{Id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<RouteDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> GetByID(long Id)
        {
            if (Id < 0)
                return Results.BadRequest(Result.Fail(ValidationError.Create("Id is required")));
            
            var result = await _routerManager.GetByIdAsync(Id);

            return result.IsSuccess
                        ? Results.Ok(result)
                            : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpGet("filter")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<Pageable<RouteDTO>>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Filter([FromQuery] RouterFilterInput model)
        {
            var result = await _routerManager.FilterAsync(model.Query,
                model.PageNumber,
                model.PageSize);

            return Results.Ok(result);
        }

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status201Created, Type = typeof(Result<RouteDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Create([FromBody] RouteInput model)
        {
            var result = await _routerManager.CreateAsync(model.ClusterId, model.RouteName, model.AuthorizationPolicy, model.CorsPolicy, model.Match, model.PathRemovePrefix);
           
            return result.IsSuccess
                ? Results.Created("", result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("{Id}")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<RouteDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Update(long Id, [FromBody] RouteInput model)
        {
            if (Id < 0)
                return Results.BadRequest(Result.Fail(ValidationError.Create("Id is required")));

            var result = await _routerManager.UpdateAsync(Id, model.ClusterId, model.RouteName, model.AuthorizationPolicy, model.CorsPolicy, model.Match, model.PathRemovePrefix);

            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("{Id}/activate")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<RouteDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Activate(long Id)
        {
            if (Id < 0)
                return Results.BadRequest(Result.Fail(ValidationError.Create("Id is required")));

            var result = await _routerManager.ActivateOrDeactivateAsync(Id, true);
            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }

        [HttpPut("{Id}/deactivate")]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result<RouteDTO>))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> Deactivate(long Id)
        {
            if (Id < 0)
                return Results.BadRequest(Result.Fail(ValidationError.Create("Id is required")));

            var result = await _routerManager.ActivateOrDeactivateAsync(Id, false);
            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }
    }
}
