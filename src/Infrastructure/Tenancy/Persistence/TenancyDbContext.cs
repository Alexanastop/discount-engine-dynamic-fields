using Infrastructure.Persistence;
using Infrastructure.Tenancy.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tenancy.Persistence;

/// <summary>
/// The tenants that may use the service, in their own schema. Tenancy belongs to no single bounded
/// context: pricing and customer fields both check the tenant against it.
/// </summary>
/// <remarks>
/// No tenant query filter here: this context is the directory of tenants itself. Other schemas don't
/// reference this table with foreign keys, so each bounded context can still move to its own database.
/// </remarks>
public sealed class TenancyDbContext(DbContextOptions<TenancyDbContext> options) : DbContext(options)
{
    public const string Schema = "tenancy";

    public DbSet<Tenant> Tenants => Set<Tenant>();

    /// <summary>SQL Server 2022+ (compatibility level 160), as every context: see <see cref="SqlServerDefaults"/>.</summary>
    public static void ConfigureSqlServer(DbContextOptionsBuilder builder, string connectionString) =>
        SqlServerDefaults.Configure(builder, connectionString, Schema);

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(TenancyDbContext).Assembly,
            type => type.Namespace == typeof(Configurations.TenantConfiguration).Namespace);
    }
}
