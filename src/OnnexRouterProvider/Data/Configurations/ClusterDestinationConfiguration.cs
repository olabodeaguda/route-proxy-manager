using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace OnnexRouterProvider.Data.Configurations
{
    public class ClusterDestinationConfiguration : IEntityTypeConfiguration<ClusterDestination>
    {
        public void Configure(EntityTypeBuilder<ClusterDestination> builder)
        {
            builder.Property(d => d.Address)
              .IsRequired()
              .HasMaxLength(200);

            builder.Property(d => d.Host)
                .HasMaxLength(200);

            builder.Property(d => d.Health)
                .HasMaxLength(200);

            builder.HasOne(d => d.Cluster)
                .WithMany(c => c.Destinations)
                .HasForeignKey(d => d.ClusterId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasIndex(d => d.Address);
            builder.HasIndex(d => d.Host);
            builder.HasIndex(d => d.Health);

        }
    }
}
