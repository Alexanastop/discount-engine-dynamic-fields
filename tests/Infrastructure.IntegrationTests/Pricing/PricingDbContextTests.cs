using Infrastructure.Tenancy;

namespace Infrastructure.IntegrationTests.Pricing;

[Collection(PricingDatabaseDefinition.Name)]
public class PricingDbContextTests(PricingDatabaseFixture database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task QueryFilter_ReturnsOnlyTheCurrentTenantsRows()
    {
        await using var demo = database.CreateContext(PricingDemoData.DemoTenantId);
        await using var other = database.CreateContext(PricingDemoData.OtherTenantId);

        var demoLists = await demo.PriceLists.Select(p => p.Name).ToListAsync(Ct);
        var otherLists = await other.PriceLists.Select(p => p.Name).ToListAsync(Ct);

        Assert.Equal(["Partner Price List"], demoLists);
        Assert.Equal(["Other Tenant Price List"], otherLists);
    }

    [Fact]
    public async Task NoTenantSet_QueryThrows()
    {
        await using var db = database.CreateContext(new TenantContext());

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.PriceLists.ToListAsync(Ct));
    }

    [Fact]
    public async Task CheckConstraint_RejectsPercentageAbove100()
    {
        var tenantId = Guid.NewGuid();
        var promotion = new Promotion
        {
            Id = Guid.NewGuid(), TenantId = tenantId, Name = "Too generous", Type = DiscountType.Percentage, Value = 150m,
            ValidFrom = TestValues.Now, ValidTo = TestValues.Now.AddDays(1), IsActive = true,
        };

        await Assert.ThrowsAsync<DbUpdateException>(() => database.SeedAsync(tenantId, promotion));
    }

    [Fact]
    public async Task CheckConstraint_RejectsFixedAmountWithoutCurrency()
    {
        var tenantId = Guid.NewGuid();
        var coupon = new Coupon
        {
            Id = Guid.NewGuid(), TenantId = tenantId, Code = "NOCURRENCY", Type = DiscountType.FixedAmount, Value = 5m,
            ValidFrom = TestValues.Now, ValidTo = TestValues.Now.AddDays(1), IsActive = true,
        };

        await Assert.ThrowsAsync<DbUpdateException>(() => database.SeedAsync(tenantId, coupon));
    }

    [Fact]
    public async Task CheckConstraint_RejectsFixedAmountNotInWholeCents()
    {
        var tenantId = Guid.NewGuid();

        await Assert.ThrowsAsync<DbUpdateException>(() => database.SeedAsync(tenantId, Coupon(tenantId, "ODD", 9.995m, "EUR")));
    }

    [Fact]
    public async Task CheckConstraint_RejectsCurrencyThatIsNotThreeLetters()
    {
        var tenantId = Guid.NewGuid();

        await Assert.ThrowsAsync<DbUpdateException>(() => database.SeedAsync(tenantId, Coupon(tenantId, "BADCURRENCY", 5m, "E1R")));
    }

    [Fact]
    public async Task ForeignKey_RejectsPriceListOfAnotherTenant()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var listOfB = new PriceList { Id = Guid.NewGuid(), TenantId = tenantB, Name = "B" };
        await database.SeedAsync(tenantB, listOfB);
        var customerOfA = new CustomerPriceList { Id = Guid.NewGuid(), TenantId = tenantA, CustomerId = Guid.NewGuid(), PriceListId = listOfB.Id };

        await Assert.ThrowsAsync<DbUpdateException>(() => database.SeedAsync(tenantA, customerOfA));
    }

    [Fact]
    public async Task UniqueIndex_RejectsTwoDiscountsWithTheSameSortOrder()
    {
        var tenantId = Guid.NewGuid();
        var list = new PriceList { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Ties" };
        await database.SeedAsync(tenantId, list);

        await Assert.ThrowsAsync<DbUpdateException>(() => database.SeedAsync(tenantId,
            new PriceListDiscount { Id = Guid.NewGuid(), TenantId = tenantId, PriceListId = list.Id, Name = "A", Type = DiscountType.FixedAmount, Value = 10m, Currency = "EUR", SortOrder = 1 },
            new PriceListDiscount { Id = Guid.NewGuid(), TenantId = tenantId, PriceListId = list.Id, Name = "B", Type = DiscountType.Percentage, Value = 50m, SortOrder = 1 }));
    }

    [Fact]
    public async Task DemoData_SeedingAgain_AddsNothing()
    {
        await using var db = database.CreateContext(PricingDemoData.DemoTenantId);

        await PricingDemoData.SeedAsync(db, Ct);

        Assert.Equal(2, await db.PriceLists.IgnoreQueryFilters().CountAsync(
            p => p.TenantId == PricingDemoData.DemoTenantId || p.TenantId == PricingDemoData.OtherTenantId, Ct));
    }

    private static Coupon Coupon(Guid tenantId, string code, decimal value, string currency) => new()
    {
        Id = Guid.NewGuid(), TenantId = tenantId, Code = code, Type = DiscountType.FixedAmount, Value = value, Currency = currency,
        ValidFrom = TestValues.Now, ValidTo = TestValues.Now.AddDays(1), IsActive = true,
    };
}
