using Infrastructure.Pricing.Persistence.Models;
using Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Pricing.Persistence;

/// <summary>
/// The pricing bounded context's own DbContext, in its own schema. Customer fields get a separate one,
/// so either context can later move to its own database or service without untangling the other.
/// </summary>
/// <remarks>
/// Registered with <c>AddDbContext</c>, not <c>AddDbContextPool</c>: the tenant comes in through the
/// constructor, and a pooled instance would keep the tenant of an earlier request.
/// </remarks>
public sealed class PricingDbContext(DbContextOptions<PricingDbContext> options, ITenantContext tenantContext)
    : DbContext(options)
{
    public const string Schema = "pricing";

    /// <summary>
    /// SQL Server 2022 (compatibility level 160) is the oldest version this runs on. EF Core only
    /// generates SQL that this version supports.
    /// </summary>
    private const int SqlServerCompatibilityLevel = 160;

    public DbSet<PriceList> PriceLists => Set<PriceList>();

    public DbSet<PriceListDiscount> PriceListDiscounts => Set<PriceListDiscount>();

    public DbSet<CustomerPriceList> CustomerPriceLists => Set<CustomerPriceList>();

    public DbSet<Promotion> Promotions => Set<Promotion>();

    public DbSet<Coupon> Coupons => Set<Coupon>();

    /// <summary>Read by the query filters; EF evaluates it per context instance, on every query.</summary>
    private Guid CurrentTenantId => tenantContext.TenantId;

    public static void ConfigureSqlServer(DbContextOptionsBuilder builder, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.UseSqlServer(connectionString, sql => sql
            .UseCompatibilityLevel(SqlServerCompatibilityLevel)
            .MigrationsHistoryTable("__EFMigrationsHistory", Schema));
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(PricingDbContext).Assembly,
            type => type.Namespace == typeof(Configurations.PriceListConfiguration).Namespace);

        // Safety net: even a query that forgets the tenant only sees the current tenant's rows.
        modelBuilder.Entity<PriceList>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<PriceListDiscount>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<CustomerPriceList>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Promotion>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
        modelBuilder.Entity<Coupon>().HasQueryFilter(x => x.TenantId == CurrentTenantId);
    }
}
