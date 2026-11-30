namespace Pricing.Domain.ValueObjects;

/// <summary>
/// Where a discount comes from, and its place in the priority order: a lower priority applies first.
/// The order of the brief (Price List, then Promotion, then Coupon) lives here, in the domain.
/// </summary>
/// <remarks>
/// A new discount type doesn't change this class: its provider creates its own source,
/// for example <c>new DiscountSource("LoyaltyPoints", 4)</c>.
/// </remarks>
public sealed record DiscountSource
{
    public static readonly DiscountSource PriceList = new("PriceList", 1);
    public static readonly DiscountSource Promotion = new("Promotion", 2);
    public static readonly DiscountSource Coupon = new("Coupon", 3);

    public string Name { get; }

    /// <summary>1 or more; a lower priority applies first.</summary>
    public int Priority { get; }

    public DiscountSource(string name, int priority)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(priority);

        Name = name;
        Priority = priority;
    }

    public override string ToString() => Name;
}
