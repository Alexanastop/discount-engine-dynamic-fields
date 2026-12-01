namespace Infrastructure.Pricing.Persistence.Models;

/// <summary>
/// A coupon code, stored in upper case, valid from <see cref="ValidFrom"/> (inclusive) to
/// <see cref="ValidTo"/> (exclusive). The code is also the name shown in the breakdown.
/// </summary>
public sealed class Coupon : IDiscountDefinition
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public required string Code { get; set; }

    public DiscountType Type { get; set; }

    public decimal Value { get; set; }

    public string? Currency { get; set; }

    public DateTimeOffset ValidFrom { get; set; }

    public DateTimeOffset ValidTo { get; set; }

    public bool IsActive { get; set; }

    string IDiscountDefinition.Name => Code;
}
