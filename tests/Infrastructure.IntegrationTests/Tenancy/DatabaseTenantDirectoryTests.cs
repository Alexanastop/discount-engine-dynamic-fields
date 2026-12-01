using Infrastructure.Tenancy;
using Infrastructure.Tenancy.Persistence;
using Infrastructure.Tenancy.Persistence.Models;

namespace Infrastructure.IntegrationTests.Tenancy;

[Collection(DatabaseDefinition.Name)]
public class DatabaseTenantDirectoryTests(DatabaseFixture database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ActiveTenant_IsActive() =>
        Assert.True(await IsActiveAsync(TenancyDemoData.DemoTenantId));

    [Fact]
    public async Task SuspendedTenant_IsNotActive() =>
        Assert.False(await IsActiveAsync(TenancyDemoData.SuspendedTenantId));

    [Fact]
    public async Task UnknownTenant_IsNotActive() =>
        Assert.False(await IsActiveAsync(Guid.NewGuid()));

    [Fact]
    public async Task DuplicateName_IsRejected()
    {
        await using var db = database.CreateTenancyContext();
        db.Tenants.Add(new Tenant { Id = Guid.NewGuid(), Name = "Demo Tenant", IsActive = true });

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
    }

    [Fact]
    public async Task Seed_RunTwice_AddsNothing()
    {
        await using var db = database.CreateTenancyContext();
        var before = await db.Tenants.CountAsync(Ct);

        await TenancyDemoData.SeedAsync(db, Ct);

        Assert.Equal(before, await db.Tenants.CountAsync(Ct));
    }

    private async Task<bool> IsActiveAsync(Guid tenantId)
    {
        await using var db = database.CreateTenancyContext();
        return await new DatabaseTenantDirectory(db).IsActiveAsync(tenantId, Ct);
    }
}
