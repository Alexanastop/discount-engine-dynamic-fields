using Pricing.Domain.ValueObjects;

namespace Api.Pricing;

/// <summary>
/// The breakdown as the API returns it. All amounts are in <see cref="Currency"/>, so it appears once.
/// </summary>
/// <param name="Currency">The currency code of every amount in the response.</param>
/// <param name="OriginalPrice">The amount the calculation started from.</param>
/// <param name="Discounts">The applied discounts, in the order they were applied.</param>
/// <param name="TotalDiscount">The sum of the discount amounts.</param>
/// <param name="FinalPrice">The price after every discount.</param>
public sealed record CalculateDiscountsResponse(
    string Currency,
    decimal OriginalPrice,
    IReadOnlyList<DiscountLineResponse> Discounts,
    decimal TotalDiscount,
    decimal FinalPrice)
{
    public static CalculateDiscountsResponse From(DiscountBreakdown breakdown)
    {
        ArgumentNullException.ThrowIfNull(breakdown);

        return new CalculateDiscountsResponse(
            breakdown.OriginalPrice.Currency,
            breakdown.OriginalPrice.Amount,
            [.. breakdown.Discounts.Select(DiscountLineResponse.From)],
            breakdown.TotalDiscount.Amount,
            breakdown.FinalPrice.Amount);
    }
}

/// <summary>One line of the breakdown.</summary>
/// <param name="Name">The Discount Name, for example "Winter Promotion" or a coupon code.</param>
/// <param name="Source">"PriceList", "Promotion" or "Coupon".</param>
/// <param name="Rule">The rule as text, for example "5%" or "10.00 EUR".</param>
/// <param name="Amount">How much was deducted.</param>
/// <param name="PriceBefore">The price this discount was calculated on.</param>
/// <param name="PriceAfter">The price after this discount.</param>
public sealed record DiscountLineResponse(
    string Name,
    string Source,
    string Rule,
    decimal Amount,
    decimal PriceBefore,
    decimal PriceAfter)
{
    public static DiscountLineResponse From(AppliedDiscount discount)
    {
        ArgumentNullException.ThrowIfNull(discount);

        return new DiscountLineResponse(
            discount.Name,
            discount.Source.Name,
            discount.Rule,
            discount.Amount.Amount,
            discount.PriceBefore.Amount,
            discount.PriceAfter.Amount);
    }
}
