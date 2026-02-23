using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace RouterProxyManager.Data
{
    public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
    {
        public AppDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>();
            
            // Use PostgreSQL for design-time migrations - uses Development database
            optionsBuilder.UseNpgsql("Host=178.62.66.201;Port=5432;Database=proxymanager;Username=postgres;Password=@Password1234;Pooling=true;Minimum Pool Size=5;Maximum Pool Size=50;SSL Mode=Disable;");

            return new AppDbContext(optionsBuilder.Options);
        }
    }
}
