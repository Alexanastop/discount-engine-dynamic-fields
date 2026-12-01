namespace Infrastructure.Pricing.Coupons;

/// <summary>
/// Validates coupon codes. Here it reads the pricing database; in a larger system it would be a call
/// to a separate coupon service, and only the implementation of this interface would change.
/// </summary>
public interface ICouponService
{
    /// <summary>
    /// The coupons among <paramref name="codes"/> that exist for the tenant, are active and valid now, and
    /// can apply to an order in <paramref name="orderCurrency"/> (a percentage always can; a fixed amount
    /// only in the same currency), in the order the codes were entered. Codes are trimmed and matched
    /// ignoring case; empty codes and repeats are skipped. The customer is passed so a real service can
    /// apply per-customer limits.
    /// </summary>
    Task<IReadOnlyList<CouponValidation>> ValidateAsync(
        Guid tenantId, Guid customerId, string orderCurrency, IReadOnlyCollection<string> codes, CancellationToken cancellationToken);
}
