using System.Text.Json;

namespace OnnexRouterProvider.Services
{
    public interface IAuditService
    {
        Task LogAsync(string entityType, long entityId, string action, object? oldValue, object? newValue, string? details = null);
    }

    public class AuditService : IAuditService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly IHttpContextAccessor _httpContextAccessor;
        private readonly ILogger<AuditService> _logger;

        public AuditService(IServiceProvider serviceProvider, IHttpContextAccessor httpContextAccessor, ILogger<AuditService> logger)
        {
            _serviceProvider = serviceProvider;
            _httpContextAccessor = httpContextAccessor;
            _logger = logger;
        }

        public async Task LogAsync(string entityType, long entityId, string action, object? oldValue, object? newValue, string? details = null)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var context = scope.ServiceProvider.GetRequiredService<Data.AppDbContext>();
                var currentUserService = scope.ServiceProvider.GetRequiredService<ICurrentUserContextService>();

                var httpContext = _httpContextAccessor.HttpContext;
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
                _logger.LogError(ex, "Failed to log audit entry for {EntityType} {EntityId}", entityType, entityId);
                // Don't throw - audit logging should not break the main operation
            }
        }
    }
}
