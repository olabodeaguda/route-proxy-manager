using Microsoft.EntityFrameworkCore;

namespace OnnexRouterProvider.Data
{
    public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
    {
        public DbSet<Cluster> Clusters { get; set; } = null!;
        public DbSet<ClusterDestination> ClusterDestinations { get; set; } = null!;
        public DbSet<Route> Routes { get; set; } = null!;
        public DbSet<AuditLog> AuditLogs { get; set; } = null!;
        public DbSet<HealthCheckConfig> HealthCheckConfigs { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            builder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        }
    }
}
