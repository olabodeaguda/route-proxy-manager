using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore;
using System.Linq;

namespace RouterProxyManager.Data.Configurations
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
            
            // Composite index for the common query pattern: active routes with clusters
            builder.HasIndex(r => new { r.IsActive, r.ClusterId })
                .HasDatabaseName("IX_Routes_IsActive_ClusterId");

             var transformsComparer = new ValueComparer<Dictionary<string, string>>(
                (left, right) =>
                    ReferenceEquals(left, right) ||
                    (left != null && right != null && left.Count == right.Count && !left.Except(right).Any()),
                value => value == null
                    ? 0
                    : value!.Aggregate(0, (hash, pair) => HashCode.Combine(hash, pair.Key, pair.Value)),
                value => value == null
                    ? new Dictionary<string, string>()
                    : value.ToDictionary(pair => pair.Key, pair => pair.Value));
            
           builder.Property(r => r.Transforms)
                .HasConversion<TransformsConverter>()
                .Metadata.SetValueComparer(transformsComparer);
        }
    }
}
