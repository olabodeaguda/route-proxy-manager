using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RouterProxyManager.Managers;
using RouterProxyManager.Models;

namespace RouterProxyManager.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Policy = Constants.PolicyAdmin)]
    public class RouteSyncController(IReverseProxyConfigProviderManager configProviderManager, ILogger<RouteSyncController> logger) : ControllerBase
    {

        [HttpPost]
        [ProducesResponseType(StatusCodes.Status200OK, Type = typeof(Result))]
        [ProducesResponseType(StatusCodes.Status400BadRequest, Type = typeof(Result))]
        public async Task<IResult> SyncRoutesAsync()
        {
            logger.LogInformation("Synchronizing routes configuration");
            
            var result = await configProviderManager.ReloadProxyConfigurationAsync();
            return result.IsSuccess
                ? Results.Ok(result)
                : Results.Json(result, statusCode: result.StatusCode);
        }
    }
}
