namespace Infrastructure.Pricing.Persistence.Models;

/// <summary>A tenant-wide promotion, valid from <see cref="ValidFrom"/> (inclusive) to <see cref="ValidTo"/> (exclusive).</summary>
public sealed class Promotion : IDiscountDefinition
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public required string Name { get; set; }

    public DiscountType Type { get; set; }

    public decimal Value { get; set; }

    public string? Currency { get; set; }

    public DateTimeOffset ValidFrom { get; set; }

    public DateTimeOffset ValidTo { get; set; }

    public bool IsActive { get; set; }
}
