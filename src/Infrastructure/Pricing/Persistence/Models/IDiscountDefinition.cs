namespace Infrastructure.Pricing.Persistence.Models;

/// <summary>The columns every stored discount has: a name and a percentage or a fixed amount.</summary>
public interface IDiscountDefinition
{
    string Name { get; }

    DiscountType Type { get; }

    /// <summary>The percentage (0–100) or the fixed amount.</summary>
    decimal Value { get; }

    /// <summary>A three-letter currency code; required for a fixed amount, empty for a percentage.</summary>
    string? Currency { get; }
}
