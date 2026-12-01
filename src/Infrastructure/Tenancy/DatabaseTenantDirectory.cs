using Infrastructure.Tenancy.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Tenancy;

/// <summary>
/// Looks the tenant up in the tenancy schema: one query on the primary key per request.
/// A short-lived cache would remove it if it ever showed up in measurements.
/// </summary>
public sealed class DatabaseTenantDirectory(TenancyDbContext db) : ITenantDirectory
{
    public Task<bool> IsActiveAsync(Guid tenantId, CancellationToken cancellationToken) =>
        db.Tenants.AnyAsync(t => t.Id == tenantId && t.IsActive, cancellationToken);
}
