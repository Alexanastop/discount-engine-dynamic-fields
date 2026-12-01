namespace Infrastructure.Tenancy;

/// <summary>Scoped holder of the current tenant, set once per request.</summary>
public sealed class TenantContext : ITenantContext
{
    private Guid? _tenantId;

    public Guid TenantId =>
        _tenantId ?? throw new InvalidOperationException("No tenant has been set for this request.");

    public void SetTenant(Guid tenantId)
    {
        if (tenantId == Guid.Empty)
        {
            throw new ArgumentException("Tenant id is required.", nameof(tenantId));
        }

        if (_tenantId is not null && _tenantId != tenantId)
        {
            throw new InvalidOperationException("A different tenant is already set for this request.");
        }

        _tenantId = tenantId;
    }
}
