using Infrastructure.Pricing.Mapping;
using Infrastructure.Pricing.Persistence;
using Microsoft.EntityFrameworkCore;
using Pricing.Application.Interfaces;
using Pricing.Application.Queries.CalculateDiscounts;
using Pricing.Domain.ValueObjects;

namespace Infrastructure.Pricing.Providers;

/// <summary>The discounts of the price list the customer is on, in the list's own order.</summary>
public sealed class PriceListDiscountProvider(PricingDbContext db) : IDiscountProvider
{
    public async Task<IReadOnlyList<EligibleDiscount>> GetEligibleDiscountsAsync(CalculateDiscountsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        // One query for the whole order. The tenant is filtered explicitly, and again by the global query filter.
        var discounts = await db.CustomerPriceLists
            .AsNoTracking()
            .Where(c => c.TenantId == query.TenantId && c.CustomerId == query.CustomerId)
            .SelectMany(c => c.PriceList!.Discounts)
            .OrderBy(d => d.SortOrder)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return discounts.Select(d => d.ToEligibleDiscount(DiscountSource.PriceList)).ToList();
    }
}
