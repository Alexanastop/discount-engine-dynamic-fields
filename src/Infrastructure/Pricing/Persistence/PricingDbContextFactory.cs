using Infrastructure.Persistence;
using Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure.Pricing.Persistence;

/// <summary>
/// Lets the EF Core tools (<c>dotnet ef migrations add</c>) create the context without starting the Api.
/// Uses the <c>ConnectionStrings__Default</c> environment variable, or the local default instance.
/// </summary>
public sealed class PricingDbContextFactory : IDesignTimeDbContextFactory<PricingDbContext>
{
    public PricingDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<PricingDbContext>();
        PricingDbContext.ConfigureSqlServer(options, SqlServerDefaults.ConnectionStringFromEnvironment());

        // The tools never run tenant-filtered queries; any tenant will do.
        var tenant = new TenantContext();
        tenant.SetTenant(PricingDemoData.DemoTenantId);

        return new PricingDbContext(options.Options, tenant);
    }
}
