using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;

namespace OnnexRouterProvider.Data.Configurations
{
    public class RouteConfiguration : IEntityTypeConfiguration<Route>
    {
        public void Configure(EntityTypeBuilder<Route> builder)
        {
            builder.Property(r => r.RouteName)
            .IsRequired()
            .HasMaxLength(150);

            builder.Property(r => r.AuthorizationPolicy)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(r => r.CorsPolicy)
                .IsRequired()
                .HasMaxLength(100);

            builder.Property(r => r.RateLimiterPolicy)
                .HasMaxLength(100);

            builder.HasOne(r => r.Cluster)
                .WithMany()
                .HasForeignKey(r => r.ClusterId)
                .OnDelete(DeleteBehavior.SetNull);

            builder.Property(r => r.Match).HasMaxLength(500);
            builder.Property(r => r.OutputCachePolicy).HasMaxLength(100);
            builder.Property(r => r.Timeout).HasMaxLength(50);
            builder.Property(r => r.TimeoutPolicy).HasMaxLength(100);

            builder.HasIndex(r => r.RouteName).IsUnique();
            builder.HasIndex(r => r.ClusterId);

            builder.Property(r => r.Transforms)
                .HasConversion<TransformsConverter>();
        }
    }
}
