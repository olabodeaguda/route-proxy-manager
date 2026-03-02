using System.Diagnostics;
using System.Text;

namespace RouterProxyManager.Configurations
{
    public class RequestResponseLoggingMiddleware
    {
        private readonly RequestDelegate _next;
        private readonly ILogger<RequestResponseLoggingMiddleware> _logger;

        public RequestResponseLoggingMiddleware(RequestDelegate next, ILogger<RequestResponseLoggingMiddleware> logger)
        {
            _next = next;
            _logger = logger;
        }

        public async Task InvokeAsync(HttpContext context)
        {
            // Skip logging for health check and swagger endpoints
            if (context.Request.Path.StartsWithSegments("/health") || 
                context.Request.Path.StartsWithSegments("/swagger") ||
                context.Request.Path.StartsWithSegments("/openapi"))
            {
                await _next(context);
                return;
            }

            var stopwatch = Stopwatch.StartNew();
            var requestBody = await GetRequestBody(context.Request);

            // Log incoming request
            _logger.LogInformation(
                "HTTP {Method} {Path} started. Query: {Query}, User: {User}, IP: {IP}",
                context.Request.Method,
                context.Request.Path,
                context.Request.QueryString.ToString(),
                context.User?.Identity?.Name ?? "Anonymous",
                context.Connection.RemoteIpAddress?.ToString()
            );

            // Capture response
            var originalBodyStream = context.Response.Body;
            using var responseBody = new MemoryStream();
            context.Response.Body = responseBody;

            try
            {
                await _next(context);
            }
            finally
            {
                stopwatch.Stop();

                var responseBodyText = await GetResponseBody(context.Response);
                await responseBody.CopyToAsync(originalBodyStream);

                // Log completed request with metrics
                _logger.LogInformation(
                    "HTTP {Method} {Path} completed. Status: {StatusCode}, Duration: {Duration}ms, ResponseSize: {Size}bytes",
                    context.Request.Method,
                    context.Request.Path,
                    context.Response.StatusCode,
                    stopwatch.ElapsedMilliseconds,
                    responseBody.Length
                );

                // Log error responses with more details
                if (context.Response.StatusCode >= 400)
                {
                    _logger.LogWarning(
                        "HTTP {Method} {Path} failed. Status: {StatusCode}, Duration: {Duration}ms, RequestBody: {RequestBody}, ResponseBody: {ResponseBody}",
                        context.Request.Method,
                        context.Request.Path,
                        context.Response.StatusCode,
                        stopwatch.ElapsedMilliseconds,
                        requestBody,
                        responseBodyText
                    );
                }
            }
        }

        private static async Task<string> GetRequestBody(HttpRequest request)
        {
            if (!request.ContentLength.HasValue || request.ContentLength == 0)
                return string.Empty;

            // Skip reading body for large requests (> 10KB) to improve performance
            if (request.ContentLength > 10240)
                return $"[Body too large: {request.ContentLength} bytes]";

            request.EnableBuffering();
            var buffer = new byte[Convert.ToInt32(request.ContentLength)];
            await request.Body.ReadAsync(buffer.AsMemory(0, buffer.Length));
            request.Body.Position = 0;
            
            return Encoding.UTF8.GetString(buffer);
        }

        private static async Task<string> GetResponseBody(HttpResponse response)
        {
            response.Body.Seek(0, SeekOrigin.Begin);
            
            // Skip reading response for large responses (> 10KB)
            if (response.Body.Length > 10240)
            {
                response.Body.Seek(0, SeekOrigin.Begin);
                return $"[Response too large: {response.Body.Length} bytes]";
            }
            
            var text = await new StreamReader(response.Body).ReadToEndAsync();
            response.Body.Seek(0, SeekOrigin.Begin);
            return text;
        }
    }
}
