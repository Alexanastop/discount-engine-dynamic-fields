using Infrastructure.CustomerFields.Persistence;
using Infrastructure.Persistence;
using Infrastructure.Tenancy;
using Infrastructure.Tenancy.Persistence;
using Microsoft.Data.SqlClient;

namespace Infrastructure.IntegrationTests.Fixtures;

/// <summary>
/// A real SQL Server database with the tenancy, pricing and customer fields schemas, created from the
/// migrations once per test run and dropped at the end. It uses the server of <c>ConnectionStrings__Default</c>,
/// or the local default instance, with its own database name. Each test that writes works in its own new
/// tenant, so tests don't see each other's rows and need no cleanup between them.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    private readonly string _connectionString = new SqlConnectionStringBuilder(SqlServerDefaults.ConnectionStringFromEnvironment())
    {
        InitialCatalog = $"DiscountEngineTests_{Guid.NewGuid():N}",
    }.ConnectionString;

    public PricingDbContext CreateContext(Guid tenantId)
    {
        var tenant = new TenantContext();
        tenant.SetTenant(tenantId);
        return CreateContext(tenant);
    }

    public PricingDbContext CreateContext(ITenantContext tenant)
    {
        var options = new DbContextOptionsBuilder<PricingDbContext>();
        PricingDbContext.ConfigureSqlServer(options, _connectionString);
        return new PricingDbContext(options.Options, tenant);
    }

    public CustomerFieldsDbContext CreateCustomerFieldsContext(Guid tenantId)
    {
        var tenant = new TenantContext();
        tenant.SetTenant(tenantId);

        var options = new DbContextOptionsBuilder<CustomerFieldsDbContext>();
        CustomerFieldsDbContext.ConfigureSqlServer(options, _connectionString);
        return new CustomerFieldsDbContext(options.Options, tenant);
    }

    public TenancyDbContext CreateTenancyContext()
    {
        var options = new DbContextOptionsBuilder<TenancyDbContext>();
        TenancyDbContext.ConfigureSqlServer(options, _connectionString);
        return new TenancyDbContext(options.Options);
    }

    /// <summary>Saves rows for a tenant in their own context, as a separate request would.</summary>
    public async Task SeedAsync(Guid tenantId, params object[] rows)
    {
        await using var db = CreateContext(tenantId);
        db.AddRange(rows);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask InitializeAsync()
    {
        var ct = TestContext.Current.CancellationToken;

        // Three contexts, three schemas, three migration histories, one database
        await using (var tenancy = CreateTenancyContext())
        {
            await tenancy.Database.MigrateAsync(ct);
            await TenancyDemoData.SeedAsync(tenancy, ct);
        }

        await using (var pricing = CreateContext(PricingDemoData.DemoTenantId))
        {
            await pricing.Database.MigrateAsync(ct);
            await PricingDemoData.SeedAsync(pricing, ct);
        }

        await using var customerFields = CreateCustomerFieldsContext(TenancyDemoData.DemoTenantId);
        await customerFields.Database.MigrateAsync(ct);
    }

    public async ValueTask DisposeAsync()
    {
        await using var db = CreateContext(PricingDemoData.DemoTenantId);
        await db.Database.EnsureDeletedAsync();
    }
}
