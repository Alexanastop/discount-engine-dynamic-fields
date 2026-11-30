namespace Pricing.Tests.Domain.Rules;

public class FixedAmountDiscountTests
{
    [Fact]
    public void Constructor_ZeroAmount_Throws() =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new FixedAmountDiscount(Eur(0m)));

    [Fact]
    public void CalculateOn_ReturnsTheFixedAmount() =>
        Assert.Equal(Eur(10m), new FixedAmountDiscount(Eur(10m)).CalculateOn(Eur(290.70m)));

    [Fact]
    public void Describe_ShowsAmountAndCurrency() =>
        Assert.Equal("10.00 EUR", new FixedAmountDiscount(Eur(10m)).Describe());
}
