using System.Text.Json;

namespace RouterProxyManager.Services
{
    public interface IAuditService
    {
        Task LogAsync(string entityType, long entityId, string action, object? oldValue, object? newValue, string? details = null);
    }

    public class AuditService(
        IServiceProvider serviceProvider,
        IHttpContextAccessor httpContextAccessor,
        ILogger<AuditService> logger)
        : IAuditService
    {
        public async Task LogAsync(string entityType, long entityId, string action, object? oldValue, object? newValue, string? details = null)
        {
            try
            {
                using var scope = serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<Data.AppDbContext>();
                var currentUserService = scope.ServiceProvider.GetRequiredService<ICurrentUserContextService>();

                var httpContext = httpContextAccessor.HttpContext;
                var ipAddress = httpContext?.Connection.RemoteIpAddress?.ToString();
                var userAgent = httpContext?.Request.Headers["User-Agent"].ToString();
                var userName = currentUserService.GetUserName();

                var auditLog = Data.AuditLog.Create(
                    entityType,
                    entityId,
                    action,
                    oldValue != null ? JsonSerializer.Serialize(oldValue) : null,
                    newValue != null ? JsonSerializer.Serialize(newValue) : null,
                    userName,
                    details,
                    ipAddress,
                    userAgent
                );

                context.AuditLogs.Add(auditLog);
                await context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Failed to log audit entry for {EntityType} {EntityId}", entityType, entityId);
                // Don't throw - audit logging should not break the main operation
            }
        }
    }
}
