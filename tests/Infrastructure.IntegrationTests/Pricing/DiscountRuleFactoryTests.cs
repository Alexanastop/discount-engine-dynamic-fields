using Infrastructure.Pricing.Mapping;

namespace Infrastructure.IntegrationTests.Pricing;

/// <summary>Pure mapping tests: no database needed.</summary>
public class DiscountRuleFactoryTests
{
    [Fact]
    public void Percentage_CreatesPercentageDiscount() =>
        Assert.Equal(new PercentageDiscount(5m), DiscountRuleFactory.Create(Discount(DiscountType.Percentage, 5m, null)));

    [Fact]
    public void FixedAmount_CreatesFixedAmountDiscountInItsCurrency() =>
        Assert.Equal(new FixedAmountDiscount(new Money(10m, "EUR")), DiscountRuleFactory.Create(Discount(DiscountType.FixedAmount, 10m, "EUR")));

    [Fact]
    public void FixedAmountWithoutCurrency_Throws() =>
        Assert.Throws<InvalidOperationException>(() => DiscountRuleFactory.Create(Discount(DiscountType.FixedAmount, 10m, null)));

    private static PriceListDiscount Discount(DiscountType type, decimal value, string? currency) =>
        new() { Name = "Test", Type = type, Value = value, Currency = currency };
}
