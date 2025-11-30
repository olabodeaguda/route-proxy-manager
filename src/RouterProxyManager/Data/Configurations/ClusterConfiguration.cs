using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace RouterProxyManager.Data.Configurations
{
    public class ClusterConfiguration : IEntityTypeConfiguration<Cluster>
    {
        public void Configure(EntityTypeBuilder<Cluster> builder)
        {
            builder.Property(c => c.ClusterName)
            .IsRequired()
            .HasMaxLength(100);

            builder.Property(c => c.LoadBalancingPolicy)
                .HasConversion<string>() 
                .HasDefaultValue(LoadBalancingEnum.RoundRobin)
                .IsRequired();

            builder.HasIndex(c => c.ClusterName).IsUnique();

            builder.HasOne(c => c.HealthCheckConfig)
                .WithOne(h => h.Cluster)
                .HasForeignKey<HealthCheckConfig>(h => h.ClusterId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
