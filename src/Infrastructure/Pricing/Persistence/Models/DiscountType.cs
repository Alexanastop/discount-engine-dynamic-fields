namespace Infrastructure.Pricing.Persistence.Models;

/// <summary>How a stored discount is calculated. Stored as text, so the database stays readable.</summary>
public enum DiscountType
{
    Percentage = 1,
    FixedAmount = 2,
}
