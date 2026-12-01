namespace Infrastructure.Pricing.Persistence.Models;

/// <summary>Which price list a customer is on: one per customer and tenant.</summary>
public sealed class CustomerPriceList
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid CustomerId { get; set; }

    public Guid PriceListId { get; set; }

    public PriceList? PriceList { get; set; }
}
