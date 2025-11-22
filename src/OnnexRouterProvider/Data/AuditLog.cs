namespace OnnexRouterProvider.Data
{
    public class AuditLog : Entity<long>
    {
        public string EntityType { get; set; } = string.Empty; // Route, Cluster, ClusterDestination
        public long EntityId { get; set; }
        public string Action { get; set; } = string.Empty; // Create, Update, Delete, Activate, Deactivate, Sync
        public string? OldValue { get; set; } // JSON representation of old state
        public string? NewValue { get; set; } // JSON representation of new state
        public string? Details { get; set; } // Additional context
        public string UserName { get; set; } = string.Empty;
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; }

        public static AuditLog Create(string entityType, long entityId, string action, string? oldValue, string? newValue, string userName, string? details = null, string? ipAddress = null, string? userAgent = null)
        {
            return new AuditLog
            {
                EntityType = entityType,
                EntityId = entityId,
                Action = action,
                OldValue = oldValue,
                NewValue = newValue,
                Details = details,
                UserName = userName,
                Timestamp = DateTime.UtcNow,
                IpAddress = ipAddress,
                UserAgent = userAgent,
                CreatedDate = DateTime.UtcNow,
                CreatedBy = userName,
                IsActive = true
            };
        }
    }
}
