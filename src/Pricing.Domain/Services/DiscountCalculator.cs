using Pricing.Domain.ValueObjects;

namespace Pricing.Domain.Services;

/// <summary>
/// Applies the discounts a customer is entitled to, always in priority order. Each discount is
/// calculated on the price left after the previous ones, and capped so the price never goes below zero.
/// </summary>
/// <remarks>
/// Pure and synchronous: finding the discounts (database queries, calls to other services) happens
/// in the application layer, so the rules here are tested without any I/O.
/// </remarks>
public static class DiscountCalculator
{
    public static DiscountBreakdown Apply(Money originalPrice, IEnumerable<EligibleDiscount> discounts)
    {
        ArgumentNullException.ThrowIfNull(originalPrice);
        ArgumentNullException.ThrowIfNull(discounts);

        var currentPrice = originalPrice;
        var applied = new List<AppliedDiscount>();

        // OrderBy is stable: discounts with the same priority keep the order they were given in.
        foreach (var discount in discounts.OrderBy(d => d.Source.Priority))
        {
            if (currentPrice.IsZero)
            {
                break;
            }

            var amount = discount.Rule.CalculateOn(currentPrice).Min(currentPrice);
            if (amount.IsZero)
            {
                continue;
            }

            var priceAfter = currentPrice.Subtract(amount);
            applied.Add(new AppliedDiscount(
                discount.Name, discount.Source, discount.Rule.Describe(), amount, currentPrice, priceAfter));
            currentPrice = priceAfter;
        }

        return new DiscountBreakdown(originalPrice, applied.AsReadOnly(), currentPrice);
    }
}
