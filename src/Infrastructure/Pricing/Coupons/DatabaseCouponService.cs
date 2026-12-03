using Infrastructure.Pricing.Mapping;
using Infrastructure.Pricing.Persistence;
using Infrastructure.Pricing.Persistence.Models;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Pricing.Coupons;

/// <summary>Validates coupons against the pricing database, with one query for all the codes of an order.</summary>
public sealed class DatabaseCouponService(PricingDbContext db, TimeProvider timeProvider) : ICouponService
{
    public async Task<IReadOnlyList<CouponValidation>> ValidateAsync(
        Guid tenantId, Guid customerId, string orderCurrency, IReadOnlyCollection<string> codes, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(orderCurrency);
        ArgumentNullException.ThrowIfNull(codes);

        var normalizedCodes = codes
            .Where(code => !string.IsNullOrWhiteSpace(code))
            .Select(code => code.Trim().ToUpperInvariant())
            .Distinct(StringComparer.Ordinal)
            .ToList();
        if (normalizedCodes.Count == 0)
        {
            return [];
        }

        var now = timeProvider.GetUtcNow();

        // A fixed-amount coupon in another currency can't apply; like an expired one, it's ignored
        // rather than failing the whole calculation, because the customer typed it. A percentage fits any
        // currency, even if a currency was stored with it.
        var currency = orderCurrency.Trim().ToUpperInvariant();

        // Contains becomes OPENJSON (SQL Server 2016+): one query and one parameter for all the codes.
        var coupons = await db.Coupons
            .AsNoTracking()
            .Where(c => c.TenantId == tenantId && normalizedCodes.Contains(c.Code) && c.IsActive && c.ValidFrom <= now && now < c.ValidTo)
            .Where(c => c.Type == DiscountType.Percentage || c.Currency == currency)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        // Coupons share a priority, so their order changes the price: keep the order they were entered in.
        var byCode = coupons.ToDictionary(c => c.Code, StringComparer.OrdinalIgnoreCase);
        return normalizedCodes
            .Where(byCode.ContainsKey)
            .Select(code => byCode[code])
            .Select(coupon => new CouponValidation(coupon.Code, DiscountRuleFactory.Create(coupon)))
            .ToList();
    }
}
