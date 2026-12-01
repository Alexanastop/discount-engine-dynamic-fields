namespace Infrastructure.Pricing.Persistence.Models;

/// <summary>A discount that comes with a price list.</summary>
public sealed class PriceListDiscount : IDiscountDefinition
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid PriceListId { get; set; }

    public required string Name { get; set; }

    public DiscountType Type { get; set; }

    public decimal Value { get; set; }

    public string? Currency { get; set; }

    /// <summary>The order among the discounts of the same price list.</summary>
    public int SortOrder { get; set; }
}
