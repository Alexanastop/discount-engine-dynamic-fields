using System.Globalization;
using Pricing.Domain.ValueObjects;

namespace Pricing.Domain.Rules;

/// <summary>Deducts a percentage of the current price, rounded to cents.</summary>
public sealed record PercentageDiscount : DiscountRule
{
    /// <summary>Between 0 (exclusive) and 100 (inclusive).</summary>
    public decimal Percent { get; }

    public PercentageDiscount(decimal percent)
    {
        if (percent is <= 0m or > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(percent), percent, "Percent must be greater than 0 and at most 100.");
        }

        Percent = percent;
    }

    public override Money CalculateOn(Money currentPrice)
    {
        ArgumentNullException.ThrowIfNull(currentPrice);
        return Money.RoundedToCents(currentPrice.Amount * Percent / 100m, currentPrice.Currency);
    }

    /// <summary>The percent with all its significant decimals, for example "5%" or "33.333%".</summary>
    public override string Describe() =>
        Percent.ToString("0.############################", CultureInfo.InvariantCulture) + "%";
}
