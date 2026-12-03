using Infrastructure.Pricing.Mapping;
using Infrastructure.Pricing.Persistence;
using Infrastructure.Pricing.Persistence.Models;
using Microsoft.EntityFrameworkCore;
using Pricing.Application.Interfaces;
using Pricing.Application.Queries.CalculateDiscounts;
using Pricing.Domain.ValueObjects;

namespace Infrastructure.Pricing.Providers;

/// <summary>
/// The tenant's promotions that are active and valid now and can apply to the order's currency.
/// "Now" comes from <see cref="TimeProvider"/>, so tests can fix the date.
/// </summary>
/// <remarks>
/// A promotion applies to every order of the tenant, in any currency. A percentage fits any order; a fixed
/// amount only an order in its own currency, so for the others it is skipped, as a coupon is. It's a valid
/// configuration, not an error: "10 EUR off" is right for the tenant's EUR orders.
/// </remarks>
public sealed class PromotionDiscountProvider(PricingDbContext db, TimeProvider timeProvider) : IDiscountProvider
{
    public async Task<IReadOnlyList<EligibleDiscount>> GetEligibleDiscountsAsync(CalculateDiscountsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var now = timeProvider.GetUtcNow();
        var currency = query.EligibleAmount.Currency;

        var promotions = await db.Promotions
            .AsNoTracking()
            .Where(p => p.TenantId == query.TenantId && p.IsActive && p.ValidFrom <= now && now < p.ValidTo)
            .Where(p => p.Type == DiscountType.Percentage || p.Currency == currency)
            .OrderBy(p => p.ValidFrom)
            .ThenBy(p => p.Name)
            .ThenBy(p => p.Id)   // always a defined order: promotions share a priority, so order changes the price
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return promotions.Select(p => p.ToEligibleDiscount(DiscountSource.Promotion)).ToList();
    }
}
