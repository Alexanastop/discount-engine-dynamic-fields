using Infrastructure.Pricing.Persistence.Models;
using Infrastructure.Tenancy.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Pricing.Persistence;

/// <summary>
/// Demo data that reproduces the brief's example: a customer on a 5% price list, a 10% promotion,
/// and a 10 EUR coupon. A second tenant, with the same customer id and a 20% price list, shows that
/// tenants don't see each other's data.
/// </summary>
/// <remarks>
/// Deliberately not part of the migrations, so it never reaches other environments: the Api adds it
/// in Development, and the integration tests add it to their own database.
/// </remarks>
public static class PricingDemoData
{
    // The tenants themselves are registered by TenancyDemoData
    public static readonly Guid DemoTenantId = TenancyDemoData.DemoTenantId;
    public static readonly Guid OtherTenantId = TenancyDemoData.OtherTenantId;

    /// <summary>The same customer id exists in both tenants, with different price lists.</summary>
    public static readonly Guid DemoCustomerId = new("33333333-3333-3333-3333-333333333333");

    public const string DemoCouponCode = "WELCOME10";

    private static readonly DateTimeOffset ValidFrom = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset ValidTo = new(2031, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static readonly Guid DemoPriceListId = new("44444444-4444-4444-4444-444444444441");
    private static readonly Guid OtherPriceListId = new("44444444-4444-4444-4444-444444444442");

    /// <summary>Adds the demo data, unless it's already there.</summary>
    public static async Task SeedAsync(PricingDbContext db, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(db);

        // Runs before any request, so there's no tenant yet: look across tenants on purpose.
        var alreadySeeded = await db.PriceLists
            .IgnoreQueryFilters()
            .AnyAsync(p => p.TenantId == DemoTenantId, cancellationToken)
            .ConfigureAwait(false);
        if (alreadySeeded)
        {
            return;
        }

        db.AddRange(
            new PriceList { Id = DemoPriceListId, TenantId = DemoTenantId, Name = "Partner Price List" },
            new PriceList { Id = OtherPriceListId, TenantId = OtherTenantId, Name = "Other Tenant Price List" },
            new PriceListDiscount
            {
                Id = new("55555555-5555-5555-5555-555555555551"), TenantId = DemoTenantId, PriceListId = DemoPriceListId,
                Name = "Partner Price List", Type = DiscountType.Percentage, Value = 5m, SortOrder = 1,
            },
            new PriceListDiscount
            {
                Id = new("55555555-5555-5555-5555-555555555552"), TenantId = OtherTenantId, PriceListId = OtherPriceListId,
                Name = "Other Tenant Price List", Type = DiscountType.Percentage, Value = 20m, SortOrder = 1,
            },
            new CustomerPriceList
            {
                Id = new("66666666-6666-6666-6666-666666666661"), TenantId = DemoTenantId,
                CustomerId = DemoCustomerId, PriceListId = DemoPriceListId,
            },
            new CustomerPriceList
            {
                Id = new("66666666-6666-6666-6666-666666666662"), TenantId = OtherTenantId,
                CustomerId = DemoCustomerId, PriceListId = OtherPriceListId,
            },
            new Promotion
            {
                Id = new("77777777-7777-7777-7777-777777777771"), TenantId = DemoTenantId, Name = "Winter Promotion",
                Type = DiscountType.Percentage, Value = 10m, ValidFrom = ValidFrom, ValidTo = ValidTo, IsActive = true,
            },
            new Coupon
            {
                Id = new("88888888-8888-8888-8888-888888888881"), TenantId = DemoTenantId, Code = DemoCouponCode,
                Type = DiscountType.FixedAmount, Value = 10m, Currency = "EUR",
                ValidFrom = ValidFrom, ValidTo = ValidTo, IsActive = true,
            });

        await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
    }
}
