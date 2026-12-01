using Infrastructure.Tenancy.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tenancy.Persistence;

/// <summary>
/// The demo tenants: the one of the brief's example, a second one that shows tenant isolation,
/// and a suspended one that shows the 403.
/// </summary>
/// <remarks>Like the pricing demo data, never part of the migrations.</remarks>
public static class TenancyDemoData
{
    public static readonly Guid DemoTenantId = new("11111111-1111-1111-1111-111111111111");
    public static readonly Guid OtherTenantId = new("22222222-2222-2222-2222-222222222222");
    public static readonly Guid SuspendedTenantId = new("99999999-9999-9999-9999-999999999999");

    /// <summary>Adds the demo tenants, unless they're already there.</summary>
    public static async Task SeedAsync(TenancyDbContext db, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (await db.Tenants.AnyAsync(t => t.Id == DemoTenantId, cancellationToken).ConfigureAwait(false))
        {
            return;
        }

        db.Tenants.AddRange(
            new Tenant { Id = DemoTenantId, Name = "Demo Tenant", IsActive = true },
            new Tenant { Id = OtherTenantId, Name = "Other Tenant", IsActive = true },
            new Tenant { Id = SuspendedTenantId, Name = "Suspended Tenant", IsActive = false });

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
