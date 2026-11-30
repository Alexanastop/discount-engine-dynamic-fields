using Pricing.Domain.ValueObjects;

namespace Pricing.Domain.Rules;

/// <summary>Deducts a fixed amount. The calculator caps it at the current price, so the price never goes negative.</summary>
public sealed record FixedAmountDiscount : DiscountRule
{
    public Money Amount { get; }

    public FixedAmountDiscount(Money amount)
    {
        ArgumentNullException.ThrowIfNull(amount);
        if (amount.IsZero)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "A fixed discount must be greater than zero.");
        }

        Amount = amount;
    }

    public override Money CalculateOn(Money currentPrice) => Amount;

    public override string Describe() => Amount.ToString();
}
