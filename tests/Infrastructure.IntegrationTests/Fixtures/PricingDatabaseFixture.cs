using Microsoft.Data.SqlClient;
using Infrastructure.Tenancy;

namespace Infrastructure.IntegrationTests.Fixtures;

/// <summary>
/// A real SQL Server database, created from the migrations once per test run and dropped at the end.
/// It uses the server of <c>ConnectionStrings__Default</c>, or the local default instance, with its own
/// database name. Each test works in its own new tenant, so tests don't see each other's rows and need
/// no cleanup between them.
/// </summary>
public sealed class PricingDatabaseFixture : IAsyncLifetime
{
    private readonly string _connectionString = new SqlConnectionStringBuilder(
        Environment.GetEnvironmentVariable("ConnectionStrings__Default") ?? PricingDbContextFactory.DefaultConnectionString)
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

    /// <summary>Saves rows for a tenant in their own context, as a separate request would.</summary>
    public async Task SeedAsync(Guid tenantId, params object[] rows)
    {
        await using var db = CreateContext(tenantId);
        db.AddRange(rows);
        await db.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    public async ValueTask InitializeAsync()
    {
        await using var db = CreateContext(PricingDemoData.DemoTenantId);
        await db.Database.MigrateAsync(TestContext.Current.CancellationToken);
        await PricingDemoData.SeedAsync(db, TestContext.Current.CancellationToken);
    }

    public async ValueTask DisposeAsync()
    {
        await using var db = CreateContext(PricingDemoData.DemoTenantId);
        await db.Database.EnsureDeletedAsync();
    }
}
