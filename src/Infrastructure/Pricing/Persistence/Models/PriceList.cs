namespace Infrastructure.Pricing.Persistence.Models;

/// <summary>A tenant's price list. Customers on it get its discounts.</summary>
/// <remarks>
/// A persistence model, not a domain entity: the pricing domain has no entities, only value objects.
/// Providers map these rows to domain types.
/// </remarks>
public sealed class PriceList
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public required string Name { get; set; }

    public ICollection<PriceListDiscount> Discounts { get; } = new List<PriceListDiscount>();
}
