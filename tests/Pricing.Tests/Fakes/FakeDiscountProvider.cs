namespace Pricing.Tests.Fakes;

/// <summary>A provider that returns fixed discounts, so handler tests need no database.</summary>
internal sealed class FakeDiscountProvider(params EligibleDiscount[] discounts) : IDiscountProvider
{
    public Task<IReadOnlyList<EligibleDiscount>> GetEligibleDiscountsAsync(CalculateDiscountsQuery query, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<EligibleDiscount>>(discounts);
}
