using Infrastructure.Tenancy;

namespace Infrastructure.IntegrationTests.Tenancy;

/// <summary>Unit tests: the tenant decides which data a request can see, so these rules must hold.</summary>
public class TenantContextTests
{
    [Fact]
    public void TenantId_BeforeSet_Throws() =>
        Assert.Throws<InvalidOperationException>(() => new TenantContext().TenantId);

    [Fact]
    public void SetTenant_EmptyGuid_Throws() =>
        Assert.Throws<ArgumentException>(() => new TenantContext().SetTenant(Guid.Empty));

    [Fact]
    public void SetTenant_SameTenantTwice_IsAllowed()
    {
        var tenant = new TenantContext();
        var tenantId = Guid.NewGuid();

        tenant.SetTenant(tenantId);
        tenant.SetTenant(tenantId);

        Assert.Equal(tenantId, tenant.TenantId);
    }

    [Fact]
    public void SetTenant_DifferentTenantTwice_Throws()
    {
        var tenant = new TenantContext();
        tenant.SetTenant(Guid.NewGuid());

        Assert.Throws<InvalidOperationException>(() => tenant.SetTenant(Guid.NewGuid()));
    }
}
