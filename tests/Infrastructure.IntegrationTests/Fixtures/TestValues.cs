namespace Infrastructure.IntegrationTests.Fixtures;

/// <summary>A fixed "now" and shorthands, so the tests don't depend on the real date.</summary>
internal static class TestValues
{
    public static readonly DateTimeOffset Now = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    public static FakeTimeProvider Clock() => new(Now);

    public static Money Eur(decimal amount) => new(amount, "EUR");

    public static CalculateDiscountsQuery Query(Guid tenantId, Guid customerId, decimal amount, params string[] couponCodes) =>
        new(tenantId, customerId, Eur(amount), couponCodes);
}
