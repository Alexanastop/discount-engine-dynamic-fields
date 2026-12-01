using Infrastructure.Pricing.Providers;

namespace Infrastructure.IntegrationTests.Pricing;

[Collection(PricingDatabaseDefinition.Name)]
public class PriceListDiscountProviderTests(PricingDatabaseFixture database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ReturnsTheCustomersPriceListDiscountsInSortOrder()
    {
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var priceList = new PriceList { Id = Guid.NewGuid(), TenantId = tenantId, Name = "Reseller" };
        await database.SeedAsync(tenantId,
            priceList,
            new PriceListDiscount { Id = Guid.NewGuid(), TenantId = tenantId, PriceListId = priceList.Id, Name = "Second", Type = DiscountType.FixedAmount, Value = 5m, Currency = "EUR", SortOrder = 2 },
            new PriceListDiscount { Id = Guid.NewGuid(), TenantId = tenantId, PriceListId = priceList.Id, Name = "First", Type = DiscountType.Percentage, Value = 3m, SortOrder = 1 },
            new CustomerPriceList { Id = Guid.NewGuid(), TenantId = tenantId, CustomerId = customerId, PriceListId = priceList.Id });
        await using var db = database.CreateContext(tenantId);

        var discounts = await new PriceListDiscountProvider(db).GetEligibleDiscountsAsync(TestValues.Query(tenantId, customerId, 100m), Ct);

        Assert.Collection(discounts,
            d => { Assert.Equal("First", d.Name); Assert.Equal(DiscountSource.PriceList, d.Source); Assert.Equal(new PercentageDiscount(3m), d.Rule); },
            d => { Assert.Equal("Second", d.Name); Assert.Equal(new FixedAmountDiscount(TestValues.Eur(5m)), d.Rule); });
    }

    [Fact]
    public async Task CustomerWithoutPriceList_ReturnsNothing()
    {
        var tenantId = Guid.NewGuid();
        await using var db = database.CreateContext(tenantId);

        var discounts = await new PriceListDiscountProvider(db).GetEligibleDiscountsAsync(TestValues.Query(tenantId, Guid.NewGuid(), 100m), Ct);

        Assert.Empty(discounts);
    }

    [Fact]
    public async Task SameCustomerInTwoTenants_GetsOnlyTheCurrentTenantsPriceList()
    {
        // The seed data puts the demo customer in both tenants, with different price lists
        await using var db = database.CreateContext(PricingDemoData.DemoTenantId);

        var discounts = await new PriceListDiscountProvider(db).GetEligibleDiscountsAsync(
            TestValues.Query(PricingDemoData.DemoTenantId, PricingDemoData.DemoCustomerId, 340m), Ct);

        var discount = Assert.Single(discounts);
        Assert.Equal("Partner Price List", discount.Name);
        Assert.Equal(new PercentageDiscount(5m), discount.Rule);
    }

    [Fact]
    public async Task QueryForAnotherTenant_ReturnsNothing_BecauseTheQueryFilterStillApplies()
    {
        // Defense in depth: the provider filters by the query's tenant, the DbContext by the request's tenant
        await using var db = database.CreateContext(PricingDemoData.DemoTenantId);

        var discounts = await new PriceListDiscountProvider(db).GetEligibleDiscountsAsync(
            TestValues.Query(PricingDemoData.OtherTenantId, PricingDemoData.DemoCustomerId, 340m), Ct);

        Assert.Empty(discounts);
    }
}
