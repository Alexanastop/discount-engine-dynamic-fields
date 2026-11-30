using Pricing.Domain.ValueObjects;

namespace Pricing.Domain.Rules;

/// <summary>
/// How a discount is calculated: the "Discount Type" of the brief (a percentage or a fixed amount).
/// Each rule calculates its own amount, so the calculator never switches on the type.
/// </summary>
public abstract record DiscountRule
{
    /// <summary>
    /// The discount amount for the given price. The calculator caps it at the current price,
    /// so a rule doesn't need to.
    /// </summary>
    public abstract Money CalculateOn(Money currentPrice);

    /// <summary>A short description for the breakdown, for example "5%" or "10.00 EUR".</summary>
    public abstract string Describe();
}
