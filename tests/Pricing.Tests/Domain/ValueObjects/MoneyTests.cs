using System.Globalization;

namespace Pricing.Tests.Domain.ValueObjects;

public class MoneyTests
{
    [Fact]
    public void Constructor_NegativeAmount_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(-0.01m, "EUR"));

    [Fact]
    public void Constructor_AmountNotInWholeCents_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(100.005m, "EUR"));

    [Fact]
    public void Constructor_TrailingZerosBeyondCents_AreAccepted() =>
        Assert.Equal(Eur(10m), new Money(10.000m, "EUR"));

    // decimal keeps its scale (10.0000 from a decimal(18,4) column, 100 from JSON), and serializers write it as is
    [Theory]
    [InlineData("10.0000", "10.00")]
    [InlineData("100", "100.00")]
    [InlineData("0.5", "0.50")]
    public void Constructor_StoresTheAmountWithExactlyTwoDecimals(string amount, string expected) =>
        Assert.Equal(
            expected,
            new Money(decimal.Parse(amount, CultureInfo.InvariantCulture), "EUR").Amount.ToString(CultureInfo.InvariantCulture));

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("EU")]
    [InlineData("EURO")]
    [InlineData("€")]
    [InlineData("E1R")]
    public void Constructor_CurrencyNotThreeLetterCode_Throws(string currency) =>
        Assert.Throws<ArgumentException>(() => new Money(10m, currency));

    [Fact]
    public void Constructor_NormalizesCurrencyToUpperCase() =>
        Assert.Equal("EUR", new Money(10m, " eur ").Currency);

    [Fact]
    public void Equality_IsByValue() =>
        Assert.Equal(new Money(10m, "EUR"), new Money(10m, "eur"));

    [Fact]
    public void Equality_SameAmountWithDifferentScale_IsEqualWithSameHashCode()
    {
        var plain = Eur(10m);
        var scaled = Eur(10.00m);

        Assert.Equal(plain, scaled);
        Assert.Equal(plain.GetHashCode(), scaled.GetHashCode());
    }

    [Fact]
    public void Subtract_SameCurrency_ReturnsDifference() =>
        Assert.Equal(Eur(290.70m), Eur(323m).Subtract(Eur(32.30m)));

    [Fact]
    public void Subtract_DifferentCurrency_ThrowsCurrencyMismatch() =>
        Assert.Throws<CurrencyMismatchException>(() => Eur(10m).Subtract(new Money(1m, "USD")));

    [Fact]
    public void Subtract_ResultBelowZero_ThrowsNegativeMoney() =>
        Assert.Throws<NegativeMoneyException>(() => Eur(5m).Subtract(Eur(10m)));

    [Fact]
    public void Min_ReturnsSmallerAmount() =>
        Assert.Equal(Eur(5m), Eur(10m).Min(Eur(5m)));

    [Fact]
    public void Min_DifferentCurrency_ThrowsCurrencyMismatch() =>
        Assert.Throws<CurrencyMismatchException>(() => Eur(10m).Min(new Money(5m, "USD")));

    public static TheoryData<decimal, decimal> RoundingCases => new()
    {
        { 1.005m, 1.01m },     // a half cent rounds away from zero (banker's rounding would give 1.00)
        { 0.125m, 0.13m },     // banker's rounding would give 0.12
        { 1.004m, 1.00m },
        { 22.6100m, 22.61m },
    };

    [Theory]
    [MemberData(nameof(RoundingCases))]
    public void RoundedToCents_RoundsHalfAwayFromZero(decimal unrounded, decimal expected) =>
        Assert.Equal(Eur(expected), Money.RoundedToCents(unrounded, "EUR"));

    [Fact]
    public void ToString_UsesInvariantCulture_EvenOnGreekCulture()
    {
        var previous = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("el-GR");   // would format 32,30
            Assert.Equal("32.30 EUR", Eur(32.3m).ToString());
        }
        finally
        {
            CultureInfo.CurrentCulture = previous;
        }
    }
}
