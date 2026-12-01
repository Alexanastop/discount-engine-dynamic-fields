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
    /// <summary>
    /// The local SQL Server 2022+ default instance, with Windows authentication. TrustServerCertificate
    /// accepts the self-signed certificate of a development machine; never use it against a real server.
    /// </summary>
    public const string DefaultConnectionString =
        "Server=localhost;Database=DiscountEngineDynamicFields;Trusted_Connection=True;TrustServerCertificate=True";

    public PricingDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Default") ?? DefaultConnectionString;

        var options = new DbContextOptionsBuilder<PricingDbContext>();
        PricingDbContext.ConfigureSqlServer(options, connectionString);

        // The tools never run tenant-filtered queries; any tenant will do.
        var tenant = new TenantContext();
        tenant.SetTenant(PricingDemoData.DemoTenantId);

        return new PricingDbContext(options.Options, tenant);
    }
}
