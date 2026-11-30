namespace Pricing.Domain.ValueObjects;

/// <summary>One line of the breakdown: a discount that was applied, and the price before and after it.</summary>
/// <param name="Name">The Discount Name.</param>
/// <param name="Source">Where the discount came from.</param>
/// <param name="Rule">The rule as text, for example "5%" or "10.00 EUR".</param>
/// <param name="Amount">How much was deducted.</param>
/// <param name="PriceBefore">The price this discount was calculated on.</param>
/// <param name="PriceAfter">The price after this discount.</param>
public sealed record AppliedDiscount(
    string Name,
    DiscountSource Source,
    string Rule,
    Money Amount,
    Money PriceBefore,
    Money PriceAfter);
