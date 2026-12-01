using Pricing.Domain.Rules;

namespace Infrastructure.Pricing.Coupons;

/// <summary>A valid coupon: its code, as shown in the breakdown, and its rule.</summary>
public sealed record CouponValidation(string Code, DiscountRule Rule);
