using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace RouterProxyManager.Data.Configurations
{
    public class HealthCheckConfigConfiguration : IEntityTypeConfiguration<HealthCheckConfig>
    {
        public void Configure(EntityTypeBuilder<HealthCheckConfig> builder)
        {
            builder.ToTable("HealthCheckConfigs");
            builder.HasKey(x => x.Id);
            builder.Property(x => x.Id).ValueGeneratedOnAdd();
            builder.Property(x => x.ActiveHealthCheckPath).HasMaxLength(200);
            
            builder.HasIndex(x => x.ClusterId).IsUnique();
        }
    }
}
