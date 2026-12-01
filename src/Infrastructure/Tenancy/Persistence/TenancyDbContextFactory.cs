using Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure.Tenancy.Persistence;

/// <summary>Lets the EF Core tools create the context without starting the Api.</summary>
public sealed class TenancyDbContextFactory : IDesignTimeDbContextFactory<TenancyDbContext>
{
    public TenancyDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<TenancyDbContext>();
        TenancyDbContext.ConfigureSqlServer(options, SqlServerDefaults.ConnectionStringFromEnvironment());
        return new TenancyDbContext(options.Options);
    }
}
