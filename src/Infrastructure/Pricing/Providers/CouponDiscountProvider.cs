using Infrastructure.Pricing.Coupons;
using Pricing.Application.Interfaces;
using Pricing.Application.Queries.CalculateDiscounts;
using Pricing.Domain.ValueObjects;

namespace Infrastructure.Pricing.Providers;

/// <summary>
/// The coupons entered with the order that the coupon service accepts, in the order they were entered.
/// Unknown, inactive or expired codes, and fixed-amount coupons in another currency than the order,
/// are ignored; the same code entered twice counts once.
/// </summary>
public sealed class CouponDiscountProvider(ICouponService coupons) : IDiscountProvider
{
    public async Task<IReadOnlyList<EligibleDiscount>> GetEligibleDiscountsAsync(CalculateDiscountsQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);

        var valid = await coupons
            .ValidateAsync(query.TenantId, query.CustomerId, query.EligibleAmount.Currency, query.CouponCodes, cancellationToken)
            .ConfigureAwait(false);

        return valid.Select(c => new EligibleDiscount(c.Code, DiscountSource.Coupon, c.Rule)).ToList();
    }
}
