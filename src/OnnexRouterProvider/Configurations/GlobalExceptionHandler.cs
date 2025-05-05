using Microsoft.AspNetCore.Diagnostics;
using OnnexRouterProvider.Models;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;

namespace OnnexRouterProvider.Configurations
{
    public class GlobalExceptionHandler(ILogger<GlobalExceptionHandler> logger) : IExceptionHandler
    {
        public async ValueTask<bool> TryHandleAsync(HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(httpContext);
            ArgumentNullException.ThrowIfNull(exception);

            if (httpContext.Response.HasStarted)
                return false;

            logger.LogError(exception, "An unhandled exception occurred while executing the request.");

            var (status, result) = exception switch
            {
                ValidationException validationEx => (
                    StatusCodes.Status400BadRequest,
                    Result.Fail(new Error("VALIDATION_ERROR", validationEx.Message))
                ),
                ArgumentException argEx => (
                    StatusCodes.Status400BadRequest,
                    Result.Fail(new Error("ARGUMENT_ERROR", argEx.Message))
                ),
                _ => (
                    StatusCodes.Status500InternalServerError,
                    Result.Fail(new Error("UNKNOWN_ERROR", "An unexpected error occurred, please try again later.",500))
                )
            };

            httpContext.Response.StatusCode = status;
            httpContext.Response.ContentType = "application/json";
            await httpContext.Response.WriteAsync(JsonSerializer.Serialize(result), cancellationToken);
            return true;
        }
    }
}
