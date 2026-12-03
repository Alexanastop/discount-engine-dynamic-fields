using CustomerFields.Domain.Entities;
using Infrastructure.CustomerFields.Persistence.Configurations;
using Infrastructure.Persistence;
using Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.CustomerFields.Persistence;

/// <summary>
/// The customer fields bounded context's own DbContext, in its own schema, mapping the domain's aggregates
/// directly: <see cref="CustomerField"/> with its options, and <see cref="CustomerFieldValue"/> with its history.
/// </summary>
/// <remarks>
/// The domain knows nothing about tenants: every table has a <c>TenantId</c> shadow property, which this
/// context stamps on new rows and filters every query by. Registered with <c>AddDbContext</c>, not a pool,
/// because the tenant comes in through the constructor.
/// </remarks>
public sealed class CustomerFieldsDbContext(DbContextOptions<CustomerFieldsDbContext> options, ITenantContext tenantContext)
    : DbContext(options)
{
    public const string Schema = "customerfields";

    /// <summary>The name of the shadow property that every entity of this context has.</summary>
    public const string TenantId = nameof(TenantId);

    /// <summary>The name of the concurrency token of the field and of the value aggregates.</summary>
    public const string RowVersion = nameof(RowVersion);

    public DbSet<CustomerField> CustomerFields => Set<CustomerField>();

    public DbSet<FieldOption> FieldOptions => Set<FieldOption>();

    public DbSet<CustomerFieldValue> CustomerFieldValues => Set<CustomerFieldValue>();

    public DbSet<CustomerFieldValueChange> CustomerFieldValueChanges => Set<CustomerFieldValueChange>();

    /// <summary>Read by the query filters; EF evaluates it per context instance, on every query.</summary>
    private Guid CurrentTenantId => tenantContext.TenantId;

    /// <summary>SQL Server 2022+ (compatibility level 160), as every context: see <see cref="SqlServerDefaults"/>.</summary>
    public static void ConfigureSqlServer(DbContextOptionsBuilder builder, string connectionString) =>
        SqlServerDefaults.Configure(builder, connectionString, Schema);

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        PrepareChanges();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        PrepareChanges();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(
            typeof(CustomerFieldsDbContext).Assembly,
            type => type.Namespace == typeof(Configurations.CustomerFieldConfiguration).Namespace);

        // Safety net: even a query that forgets the tenant only sees the current tenant's rows
        modelBuilder.Entity<CustomerField>().HasQueryFilter(x => EF.Property<Guid>(x, TenantId) == CurrentTenantId);
        modelBuilder.Entity<FieldOption>().HasQueryFilter(x => EF.Property<Guid>(x, TenantId) == CurrentTenantId);
        modelBuilder.Entity<CustomerFieldValue>().HasQueryFilter(x => EF.Property<Guid>(x, TenantId) == CurrentTenantId);
        modelBuilder.Entity<CustomerFieldValueChange>().HasQueryFilter(x => EF.Property<Guid>(x, TenantId) == CurrentTenantId);
    }

    private void PrepareChanges()
    {
        // Finds the history entries added to a loaded value's collection, and the options changed in a
        // loaded dropdown, so the two steps below see them
        ChangeTracker.DetectChanges();

        StampTenantOnNewRows();
        TouchFieldsWithChangedOptions();
    }

    /// <summary>
    /// Gives every new row the current tenant. The aggregate roots first: EF then copies the tenant into
    /// their new options and history entries, whose foreign keys include it. The second pass only sets
    /// what is still missing, so it agrees with the first.
    /// </summary>
    private void StampTenantOnNewRows()
    {
        var added = ChangeTracker.Entries()
            .Where(entry => entry.State == EntityState.Added)
            .OrderBy(entry => entry.Entity is CustomerField or CustomerFieldValue ? 0 : 1)
            .ToList();

        var tenantId = CurrentTenantId;
        foreach (var entry in added)
        {
            var property = entry.Property(TenantId);
            if (!Equals(property.CurrentValue, tenantId))
            {
                property.CurrentValue = tenantId;
            }
        }
    }

    /// <summary>
    /// A changed, added or removed option is a change to its dropdown: the dropdown's row is updated too, so
    /// its <see cref="RowVersion"/> is checked and moves on. Without this, two requests that each deactivate a
    /// different option would never conflict. The update sets <c>IsActive</c> to its own value: no data changes.
    /// </summary>
    /// <remarks>
    /// Today options only change (deactivation); adding them is a next step, and it is covered already.
    /// A new dropdown is skipped: it's inserted, so there is nothing to conflict with.
    /// </remarks>
    private void TouchFieldsWithChangedOptions()
    {
        var changedFieldIds = ChangeTracker.Entries<FieldOption>()
            .Where(option => option.State is EntityState.Modified or EntityState.Added or EntityState.Deleted)
            .Select(option => (Guid)option.Property(FieldOptionConfiguration.FieldId).CurrentValue!)
            .ToHashSet();

        foreach (var field in ChangeTracker.Entries<CustomerField>())
        {
            // Only a field loaded as it is: a new one is inserted anyway, and a modified one is already updated
            if (field.State == EntityState.Unchanged && changedFieldIds.Contains(field.Entity.Id))
            {
                field.Property(x => x.IsActive).IsModified = true;
            }
        }
    }
}
