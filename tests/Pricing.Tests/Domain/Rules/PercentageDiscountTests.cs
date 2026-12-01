namespace Pricing.Tests.Domain.Rules;

public class PercentageDiscountTests
{
    public static TheoryData<decimal> OutOfRange => new() { 0m, -5m, 100.01m };

    [Theory]
    [MemberData(nameof(OutOfRange))]
    public void Constructor_PercentOutOfRange_Throws(decimal percent) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new PercentageDiscount(percent));

    public static TheoryData<decimal, decimal, decimal> Calculations => new()
    {
        { 340m, 5m, 17.00m },        // Price List line of the brief's example
        { 323m, 10m, 32.30m },       // Promotion line of the brief's example
        { 323m, 7m, 22.61m },        // exactly 22.61
        { 99.99m, 33.33m, 33.33m },  // 33.326667 rounds to 33.33
        { 50m, 100m, 50m },
    };

    [Theory]
    [MemberData(nameof(Calculations))]
    public void CalculateOn_ReturnsPercentOfPriceRoundedToCents(decimal price, decimal percent, decimal expected) =>
        Assert.Equal(Eur(expected), new PercentageDiscount(percent).CalculateOn(Eur(price)));

    // Multiplying by the percent first (price * 10 / 100) overflows decimal for huge prices,
    // although the result fits; this is the price left after 5% in a request of 1e28
    public static TheoryData<decimal, decimal, decimal> HugePrices => new()
    {
        { 9_500_000_000_000_000_000_000_000_000m, 10m, 950_000_000_000_000_000_000_000_000m },
        { decimal.MaxValue, 100m, decimal.MaxValue },
    };

    [Theory]
    [MemberData(nameof(HugePrices))]
    public void CalculateOn_HugePrice_DoesNotOverflow(decimal price, decimal percent, decimal expected) =>
        Assert.Equal(Eur(expected), new PercentageDiscount(percent).CalculateOn(Eur(price)));

    public static TheoryData<decimal, string> Descriptions => new()
    {
        { 5m, "5%" },
        { 12.5m, "12.5%" },
        { 12.50m, "12.5%" },
        { 33.333m, "33.333%" },
    };

    [Theory]
    [MemberData(nameof(Descriptions))]
    public void Describe_KeepsAllSignificantDecimals(decimal percent, string expected) =>
        Assert.Equal(expected, new PercentageDiscount(percent).Describe());
}
