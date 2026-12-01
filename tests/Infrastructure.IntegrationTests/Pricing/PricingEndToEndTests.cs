using Infrastructure.Pricing.Coupons;
using Infrastructure.Pricing.Providers;
using Pricing.Application.Interfaces;

namespace Infrastructure.IntegrationTests.Pricing;

/// <summary>The real handler, the three real providers and the seed data, against SQL Server.</summary>
[Collection(PricingDatabaseDefinition.Name)]
public class PricingEndToEndTests(PricingDatabaseFixture database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SeedData_GivesTheBriefsExample_280_70()
    {
        var result = await CalculateAsync(PricingDemoData.DemoTenantId, 340m, PricingDemoData.DemoCouponCode);

        Assert.Equal(["Partner Price List", "Winter Promotion", "WELCOME10"], result.Discounts.Select(d => d.Name));
        Assert.Equal([TestValues.Eur(17m), TestValues.Eur(32.30m), TestValues.Eur(10m)], result.Discounts.Select(d => d.Amount));
        Assert.Equal(TestValues.Eur(280.70m), result.FinalPrice);
    }

    [Fact]
    public async Task OtherTenant_SameCustomer_GetsOnlyItsOwnDiscounts()
    {
        // 20% price list only: the promotion and the coupon belong to the demo tenant
        var result = await CalculateAsync(PricingDemoData.OtherTenantId, 340m, PricingDemoData.DemoCouponCode);

        Assert.Equal("Other Tenant Price List", Assert.Single(result.Discounts).Name);
        Assert.Equal(TestValues.Eur(272m), result.FinalPrice);
    }

    private async Task<DiscountBreakdown> CalculateAsync(Guid tenantId, decimal amount, params string[] couponCodes)
    {
        await using var db = database.CreateContext(tenantId);
        var clock = TestValues.Clock();
        IDiscountProvider[] providers =
        [
            new CouponDiscountProvider(new DatabaseCouponService(db, clock)),
            new PromotionDiscountProvider(db, clock),
            new PriceListDiscountProvider(db),
        ];

        return await new CalculateDiscountsHandler(providers)
            .HandleAsync(TestValues.Query(tenantId, PricingDemoData.DemoCustomerId, amount, couponCodes), Ct);
    }
}
