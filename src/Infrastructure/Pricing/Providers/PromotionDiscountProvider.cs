using Infrastructure.Pricing.Mapping;
using Infrastructure.Pricing.Persistence;
using Microsoft.EntityFrameworkCore;
using Pricing.Application.Interfaces;
using Pricing.Application.Queries.CalculateDiscounts;
using Pricing.Domain.ValueObjects;

namespace Infrastructure.Pricing.Providers;

/// <summary>
/// The tenant's promotions that are active and valid now. "Now" comes from <see cref="TimeProvider"/>,
/// so tests can fix the date.
/// </summary>
public sealed class PromotionDiscountProvider(PricingDbContext db, TimeProvider timeProvider) : IDiscountProvider
{
    public async Task<IReadOnlyList<EligibleDiscount>> GetEligibleDiscountsAsync(CalculateDiscountsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var now = timeProvider.GetUtcNow();

        var promotions = await db.Promotions
            .AsNoTracking()
            .Where(p => p.TenantId == query.TenantId && p.IsActive && p.ValidFrom <= now && now < p.ValidTo)
            .OrderBy(p => p.ValidFrom)
            .ThenBy(p => p.Name)
            .ThenBy(p => p.Id)   // always a defined order: promotions share a priority, so order changes the price
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return promotions.Select(p => p.ToEligibleDiscount(DiscountSource.Promotion)).ToList();
    }
}
