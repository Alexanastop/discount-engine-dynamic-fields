using Infrastructure.Pricing.Persistence.Models;
using Pricing.Domain.Rules;
using Pricing.Domain.ValueObjects;

namespace Infrastructure.Pricing.Mapping;

/// <summary>
/// Turns stored discount columns into domain rules. The one switch on the discount type lives here,
/// at the boundary between the database and the domain, not in the domain logic.
/// </summary>
public static class DiscountRuleFactory
{
    /// <exception cref="InvalidOperationException">The stored data is invalid, for example a fixed amount with no currency.</exception>
    public static DiscountRule Create(IDiscountDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);

        return definition.Type switch
        {
            DiscountType.Percentage => new PercentageDiscount(definition.Value),
            DiscountType.FixedAmount => new FixedAmountDiscount(new Money(
                definition.Value,
                definition.Currency ?? throw new InvalidOperationException($"Fixed discount '{definition.Name}' has no currency."))),
            _ => throw new InvalidOperationException($"Discount '{definition.Name}' has an unknown type: {definition.Type}."),
        };
    }

    public static EligibleDiscount ToEligibleDiscount(this IDiscountDefinition definition, DiscountSource source)
    {
        ArgumentNullException.ThrowIfNull(definition);
        return new EligibleDiscount(definition.Name, source, Create(definition));
    }
}
