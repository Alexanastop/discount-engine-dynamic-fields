using Infrastructure.Persistence;
using Infrastructure.Tenancy;
using Infrastructure.Tenancy.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Infrastructure.CustomerFields.Persistence;

/// <summary>
/// Lets the EF Core tools (<c>dotnet ef migrations add</c>) create the context without starting the Api.
/// Uses the <c>ConnectionStrings__Default</c> environment variable, or the local default instance.
/// </summary>
public sealed class CustomerFieldsDbContextFactory : IDesignTimeDbContextFactory<CustomerFieldsDbContext>
{
    public CustomerFieldsDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<CustomerFieldsDbContext>();
        CustomerFieldsDbContext.ConfigureSqlServer(options, SqlServerDefaults.ConnectionStringFromEnvironment());

        // The tools never run tenant-filtered queries; any tenant will do
        var tenant = new TenantContext();
        tenant.SetTenant(TenancyDemoData.DemoTenantId);

        return new CustomerFieldsDbContext(options.Options, tenant);
    }
}
