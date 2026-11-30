using Pricing.Domain.ValueObjects;

namespace Pricing.Application.Queries.CalculateDiscounts;

/// <summary>
/// The order as the discount subsystem sees it: who is buying, the amount that discounts may apply to,
/// and any coupon codes entered. Providers use it to find the discounts the customer is entitled to.
/// </summary>
/// <param name="TenantId">The tenant the order belongs to; providers only read that tenant's data.</param>
/// <param name="CustomerId">The customer placing the order.</param>
/// <param name="EligibleAmount">The part of the order price that discounts may apply to.</param>
/// <param name="CouponCodes">Coupon codes entered with the order; empty when there are none.</param>
public sealed record CalculateDiscountsQuery(
    Guid TenantId,
    Guid CustomerId,
    Money EligibleAmount,
    IReadOnlyCollection<string> CouponCodes);
