namespace Pricing.Domain.ValueObjects;

/// <summary>The output of the discount subsystem: the applied discounts in order, and the final price.</summary>
public sealed record DiscountBreakdown(
    Money OriginalPrice,
    IReadOnlyList<AppliedDiscount> Discounts,
    Money FinalPrice)
{
    public Money TotalDiscount => OriginalPrice.Subtract(FinalPrice);
}
