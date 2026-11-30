using Pricing.Application.Queries.CalculateDiscounts;
using Pricing.Domain.ValueObjects;

namespace Pricing.Application.Interfaces;

/// <summary>
/// One type of discount (Price List, Promotion, Coupon, ...). Finding which discounts apply can take
/// database queries or calls to other services, so it's async, and Infrastructure implements it.
/// </summary>
/// <remarks>
/// Each discount carries its <see cref="DiscountSource"/>, whose priority decides when it is applied,
/// so providers can be called in any order. A new discount type is a new provider; nothing else changes.
/// </remarks>
public interface IDiscountProvider
{
    /// <summary>
    /// The discounts of this type that apply to the order, in the order they should be applied
    /// among themselves. Returns an empty list when none apply.
    /// </summary>
    Task<IReadOnlyList<EligibleDiscount>> GetEligibleDiscountsAsync(CalculateDiscountsQuery query, CancellationToken cancellationToken);
}
