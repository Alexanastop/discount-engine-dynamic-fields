using Infrastructure.Pricing.Coupons;
using Infrastructure.Pricing.Providers;

namespace Infrastructure.IntegrationTests.Pricing;

[Collection(DatabaseDefinition.Name)]
public class CouponDiscountProviderTests(DatabaseFixture database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task ValidCode_IsReturned_IgnoringCaseAndSpaces()
    {
        var tenantId = Guid.NewGuid();
        await database.SeedAsync(tenantId, Coupon(tenantId, "SAVE5"));

        var discounts = await GetDiscountsAsync(tenantId, " save5 ");

        var discount = Assert.Single(discounts);
        Assert.Equal("SAVE5", discount.Name);
        Assert.Equal(DiscountSource.Coupon, discount.Source);
        Assert.Equal(new FixedAmountDiscount(TestValues.Eur(5m)), discount.Rule);
    }

    [Fact]
    public async Task UnknownExpiredOrInactiveCodes_AreIgnored()
    {
        var tenantId = Guid.NewGuid();
        await database.SeedAsync(tenantId,
            Coupon(tenantId, "EXPIRED", validTo: TestValues.Now),
            Coupon(tenantId, "SWITCHEDOFF", isActive: false));

        var discounts = await GetDiscountsAsync(tenantId, "UNKNOWN", "EXPIRED", "SWITCHEDOFF");

        Assert.Empty(discounts);
    }

    [Fact]
    public async Task SameCodeTwice_CountsOnce()
    {
        var tenantId = Guid.NewGuid();
        await database.SeedAsync(tenantId, Coupon(tenantId, "SAVE5"));

        var discounts = await GetDiscountsAsync(tenantId, "SAVE5", "save5");

        Assert.Single(discounts);
    }

    [Fact]
    public async Task Coupons_KeepTheOrderTheyWereEntered()
    {
        // Coupons share a priority, so their order changes the price
        var tenantId = Guid.NewGuid();
        await database.SeedAsync(tenantId, Coupon(tenantId, "AAA"), Coupon(tenantId, "BBB"));

        var bThenA = await GetDiscountsAsync(tenantId, "BBB", "AAA");
        var aThenB = await GetDiscountsAsync(tenantId, "AAA", "BBB");

        Assert.Equal(["BBB", "AAA"], bThenA.Select(d => d.Name));
        Assert.Equal(["AAA", "BBB"], aThenB.Select(d => d.Name));
    }

    [Fact]
    public async Task AnotherTenantsCoupon_IsIgnored()
    {
        // WELCOME10 exists only in the demo tenant
        var discounts = await GetDiscountsAsync(PricingDemoData.OtherTenantId, PricingDemoData.DemoCouponCode);

        Assert.Empty(discounts);
    }

    [Fact]
    public async Task FixedCouponInAnotherCurrency_IsIgnored_PercentageCouponStillApplies()
    {
        // The order is in EUR (TestValues.Query): a 10 USD coupon can't apply, a 5% coupon can
        var tenantId = Guid.NewGuid();
        var usdCoupon = Coupon(tenantId, "USD10");
        usdCoupon.Value = 10m;
        usdCoupon.Currency = "USD";
        var percentCoupon = Coupon(tenantId, "PCT5");
        percentCoupon.Type = DiscountType.Percentage;
        percentCoupon.Currency = null;
        await database.SeedAsync(tenantId, usdCoupon, percentCoupon);

        var discounts = await GetDiscountsAsync(tenantId, "USD10", "PCT5");

        var discount = Assert.Single(discounts);
        Assert.Equal("PCT5", discount.Name);
        Assert.Equal(new PercentageDiscount(5m), discount.Rule);
    }

    [Fact]
    public async Task PercentageCouponWithACurrency_StillApplies()
    {
        // The database allows a currency on a percentage; it doesn't limit where the percentage applies
        var tenantId = Guid.NewGuid();
        var coupon = Coupon(tenantId, "PCT5USD");
        coupon.Type = DiscountType.Percentage;
        coupon.Currency = "USD";
        await database.SeedAsync(tenantId, coupon);

        var discounts = await GetDiscountsAsync(tenantId, "PCT5USD");

        Assert.Equal(new PercentageDiscount(5m), Assert.Single(discounts).Rule);
    }

    private async Task<IReadOnlyList<EligibleDiscount>> GetDiscountsAsync(Guid tenantId, params string[] codes)
    {
        await using var db = database.CreateContext(tenantId);
        var provider = new CouponDiscountProvider(new DatabaseCouponService(db, TestValues.Clock()));
        return await provider.GetEligibleDiscountsAsync(TestValues.Query(tenantId, Guid.NewGuid(), 100m, codes), Ct);
    }

    private static Coupon Coupon(Guid tenantId, string code, DateTimeOffset? validTo = null, bool isActive = true) => new()
    {
        Id = Guid.NewGuid(), TenantId = tenantId, Code = code, Type = DiscountType.FixedAmount, Value = 5m, Currency = "EUR",
        ValidFrom = TestValues.Now.AddDays(-30), ValidTo = validTo ?? TestValues.Now.AddDays(30), IsActive = isActive,
    };
}
