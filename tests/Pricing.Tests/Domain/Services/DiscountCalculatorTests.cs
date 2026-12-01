namespace Pricing.Tests.Domain.Services;

public class DiscountCalculatorTests
{
    [Fact]
    public void Apply_AssignmentExample_Returns280_70()
    {
        // Price List 5%, Promotion 10%, Coupon -10 EUR on 340 EUR, as in the brief
        var result = DiscountCalculator.Apply(Eur(340m), [PartnerPriceList, WinterPromotion, Welcome10Coupon]);

        Assert.Collection(result.Discounts,
            d => { Assert.Equal("Partner Price List", d.Name); Assert.Equal(Eur(17.00m), d.Amount); Assert.Equal("5%", d.Rule); },
            d => { Assert.Equal("Winter Promotion", d.Name); Assert.Equal(Eur(32.30m), d.Amount); Assert.Equal("10%", d.Rule); },
            d => { Assert.Equal("WELCOME10", d.Name); Assert.Equal(Eur(10.00m), d.Amount); Assert.Equal("10.00 EUR", d.Rule); });
        Assert.Equal(Eur(340m), result.OriginalPrice);
        Assert.Equal(Eur(280.70m), result.FinalPrice);
        Assert.Equal(Eur(59.30m), result.TotalDiscount);
    }

    [Fact]
    public void Apply_DiscountsGivenOutOfOrder_AreAppliedByPriority()
    {
        var result = DiscountCalculator.Apply(Eur(340m), [Welcome10Coupon, WinterPromotion, PartnerPriceList]);

        Assert.Equal([DiscountSource.PriceList, DiscountSource.Promotion, DiscountSource.Coupon], result.Discounts.Select(d => d.Source));
        Assert.Equal(Eur(280.70m), result.FinalPrice);
    }

    [Fact]
    public void Apply_PercentageIsCalculatedOnRemainingPrice()
    {
        var result = DiscountCalculator.Apply(Eur(340m), [PartnerPriceList, WinterPromotion]);

        var promotion = result.Discounts[1];
        Assert.Equal(Eur(323m), promotion.PriceBefore);   // not 340
        Assert.Equal(Eur(32.30m), promotion.Amount);      // not 34
    }

    [Fact]
    public void Apply_SameSource_KeepsTheGivenOrder()
    {
        // Same priority, and the order matters: 10 EUR then 50% gives 45, 50% then 10 EUR would give 40
        var result = DiscountCalculator.Apply(Eur(100m), [
            Fixed("Loyalty Bonus", DiscountSource.Promotion, 10),
            Percent("Half Price", DiscountSource.Promotion, 50),
        ]);

        Assert.Equal(["Loyalty Bonus", "Half Price"], result.Discounts.Select(d => d.Name));
        Assert.Equal(Eur(45m), result.FinalPrice);
    }

    [Fact]
    public void Apply_NewSource_IsAppliedWithoutCalculatorChanges()
    {
        // A discount type the domain has never heard of only needs its own source and priority
        var loyaltyPoints = new DiscountSource("LoyaltyPoints", 4);

        var result = DiscountCalculator.Apply(Eur(340m), [
            Fixed("Points redeemed", loyaltyPoints, 2.70m), PartnerPriceList, WinterPromotion, Welcome10Coupon,
        ]);

        Assert.Equal(loyaltyPoints, result.Discounts[^1].Source);
        Assert.Equal(Eur(278m), result.FinalPrice);
    }

    [Fact]
    public void Apply_NoDiscounts_ReturnsOriginalPrice()
    {
        var result = DiscountCalculator.Apply(Eur(340m), []);

        Assert.Empty(result.Discounts);
        Assert.Equal(Eur(340m), result.FinalPrice);
        Assert.Equal(Eur(0m), result.TotalDiscount);
    }

    [Fact]
    public void Apply_ZeroOriginalPrice_ReturnsEmptyBreakdown()
    {
        var result = DiscountCalculator.Apply(Eur(0m), [PartnerPriceList, Welcome10Coupon]);

        Assert.Empty(result.Discounts);
        Assert.Equal(Eur(0m), result.FinalPrice);
    }

    [Fact]
    public void Apply_FixedDiscountLargerThanRemaining_IsCappedAndFinalPriceIsZero()
    {
        var result = DiscountCalculator.Apply(Eur(30m), [Fixed("BIG50", DiscountSource.Coupon, 50)]);

        Assert.Equal(Eur(30m), Assert.Single(result.Discounts).Amount);
        Assert.Equal(Eur(0m), result.FinalPrice);
    }

    [Fact]
    public void Apply_PriceReachesZero_SkipsRemainingDiscounts()
    {
        var result = DiscountCalculator.Apply(Eur(340m), [
            Percent("Full discount", DiscountSource.PriceList, 100), WinterPromotion, Welcome10Coupon,
        ]);

        Assert.Equal("Full discount", Assert.Single(result.Discounts).Name);
        Assert.Equal(Eur(0m), result.FinalPrice);
    }

    [Fact]
    public void Apply_DiscountThatRoundsToZero_IsNotListed()
    {
        // 5% of 0.05 EUR is 0.0025 EUR, which rounds to 0.00
        var result = DiscountCalculator.Apply(Eur(0.05m), [Percent("Tiny", DiscountSource.Promotion, 5)]);

        Assert.Empty(result.Discounts);
        Assert.Equal(Eur(0.05m), result.FinalPrice);
    }

    public static TheoryData<decimal, decimal, decimal, decimal> RoundingCases => new()
    {
        { 99.99m, 7m, 13m, 33.33m },
        { 340m, 5m, 10m, 3m },
        { 19.99m, 33.33m, 12.5m, 7m },
        { 0.05m, 50m, 50m, 50m },
    };

    [Theory]
    [MemberData(nameof(RoundingCases))]
    public void Apply_LineAmountsSumExactlyToTotalDiscount(decimal price, decimal priceList, decimal promotion, decimal coupon)
    {
        var result = DiscountCalculator.Apply(Eur(price), [
            Percent("A", DiscountSource.PriceList, priceList),
            Percent("B", DiscountSource.Promotion, promotion),
            Percent("C", DiscountSource.Coupon, coupon),
        ]);

        Assert.Equal(result.TotalDiscount.Amount, result.Discounts.Sum(d => d.Amount.Amount));
        Assert.All(result.Discounts, d => Assert.Equal(d.PriceAfter, d.PriceBefore.Subtract(d.Amount)));
    }

    [Fact]
    public void Apply_FixedDiscountInAnotherCurrency_ThrowsCurrencyMismatch() =>
        Assert.Throws<CurrencyMismatchException>(() => DiscountCalculator.Apply(Eur(100m), [
            new EligibleDiscount("USD price list discount", DiscountSource.PriceList, new FixedAmountDiscount(new Money(10m, "USD"))),
        ]));
}
