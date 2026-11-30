using Pricing.Application.Interfaces;
using Pricing.Domain.Services;
using Pricing.Domain.ValueObjects;

namespace Pricing.Application.Queries.CalculateDiscounts;

/// <summary>
/// Collects the eligible discounts from every provider, then lets the domain apply them in priority order.
/// </summary>
/// <remarks>
/// Providers are called one after another, not in parallel: database-backed providers share one
/// DbContext, which doesn't allow parallel queries. If a provider fails, the whole calculation fails,
/// because a price without one of the customer's discounts would be wrong.
/// </remarks>
public sealed class CalculateDiscountsHandler
{
    private readonly IReadOnlyList<IDiscountProvider> _providers;

    public CalculateDiscountsHandler(IEnumerable<IDiscountProvider> providers)
    {
        ArgumentNullException.ThrowIfNull(providers);
        _providers = providers.ToList();
    }

    public async Task<DiscountBreakdown> HandleAsync(CalculateDiscountsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var eligible = new List<EligibleDiscount>();
        foreach (var provider in _providers)
        {
            var discounts = await provider.GetEligibleDiscountsAsync(query, cancellationToken).ConfigureAwait(false);
            eligible.AddRange(discounts);
        }

        return DiscountCalculator.Apply(query.EligibleAmount, eligible);
    }
}
