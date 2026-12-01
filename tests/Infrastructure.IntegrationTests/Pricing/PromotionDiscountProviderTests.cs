using Infrastructure.Pricing.Providers;

namespace Infrastructure.IntegrationTests.Pricing;

[Collection(PricingDatabaseDefinition.Name)]
public class PromotionDiscountProviderTests(PricingDatabaseFixture database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task OnlyActivePromotionsValidNow_AreReturned()
    {
        var tenantId = Guid.NewGuid();
        var now = TestValues.Now;
        await database.SeedAsync(tenantId,
            Promotion(tenantId, "Running", now.AddDays(-10), now.AddDays(10)),
            Promotion(tenantId, "Starts tomorrow", now.AddDays(1), now.AddDays(10)),
            Promotion(tenantId, "Ended exactly now", now.AddDays(-10), now),
            Promotion(tenantId, "Switched off", now.AddDays(-10), now.AddDays(10), isActive: false));
        await using var db = database.CreateContext(tenantId);

        var discounts = await new PromotionDiscountProvider(db, TestValues.Clock())
            .GetEligibleDiscountsAsync(TestValues.Query(tenantId, Guid.NewGuid(), 100m), Ct);

        var discount = Assert.Single(discounts);
        Assert.Equal("Running", discount.Name);
        Assert.Equal(DiscountSource.Promotion, discount.Source);
    }

    [Fact]
    public async Task PromotionStartingExactlyNow_IsReturned()
    {
        var tenantId = Guid.NewGuid();
        await database.SeedAsync(tenantId, Promotion(tenantId, "Starts now", TestValues.Now, TestValues.Now.AddDays(1)));
        await using var db = database.CreateContext(tenantId);

        var discounts = await new PromotionDiscountProvider(db, TestValues.Clock())
            .GetEligibleDiscountsAsync(TestValues.Query(tenantId, Guid.NewGuid(), 100m), Ct);

        Assert.Equal("Starts now", Assert.Single(discounts).Name);
    }

    [Fact]
    public async Task SeveralActivePromotions_AreOrderedByStartThenName()
    {
        var tenantId = Guid.NewGuid();
        var now = TestValues.Now;
        await database.SeedAsync(tenantId,
            Promotion(tenantId, "Beta", now.AddDays(-5), now.AddDays(10)),
            Promotion(tenantId, "Zeta", now.AddDays(-10), now.AddDays(10)),
            Promotion(tenantId, "Alpha", now.AddDays(-5), now.AddDays(10)));
        await using var db = database.CreateContext(tenantId);

        var discounts = await new PromotionDiscountProvider(db, TestValues.Clock())
            .GetEligibleDiscountsAsync(TestValues.Query(tenantId, Guid.NewGuid(), 100m), Ct);

        Assert.Equal(["Zeta", "Alpha", "Beta"], discounts.Select(d => d.Name));
    }

    private static Promotion Promotion(Guid tenantId, string name, DateTimeOffset from, DateTimeOffset to, bool isActive = true) => new()
    {
        Id = Guid.NewGuid(), TenantId = tenantId, Name = name, Type = DiscountType.Percentage, Value = 10m,
        ValidFrom = from, ValidTo = to, IsActive = isActive,
    };
}
