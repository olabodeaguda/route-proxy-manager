using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace OnnexRouterProvider.Data
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            
            // Use SQLite for design-time migrations to avoid connection issues
            optionsBuilder.UseMySql(
                "Server=localhost;Database=design_time_db;",
                new MySqlServerVersion(new Version(8, 0, 21))
            );

            return new AppDbContext(optionsBuilder.Options);
        }
    }
}
