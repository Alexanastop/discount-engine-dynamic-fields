namespace Pricing.Tests.Fakes;

/// <summary>Shorthands that keep the tests close to the wording of the brief.</summary>
internal static class TestData
{
    public static Money Eur(decimal amount) => new(amount, "EUR");

    public static CalculateDiscountsQuery Query(decimal eligibleAmount, params string[] couponCodes) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Eur(eligibleAmount), couponCodes);

    public static EligibleDiscount Percent(string name, DiscountSource source, decimal percent) =>
        new(name, source, new PercentageDiscount(percent));

    public static EligibleDiscount Fixed(string name, DiscountSource source, decimal amount) =>
        new(name, source, new FixedAmountDiscount(Eur(amount)));

    // The three discounts of the brief's example: 5%, 10% and 10 EUR off 340 EUR.
    public static EligibleDiscount PartnerPriceList => Percent("Partner Price List", DiscountSource.PriceList, 5);
    public static EligibleDiscount WinterPromotion => Percent("Winter Promotion", DiscountSource.Promotion, 10);
    public static EligibleDiscount Welcome10Coupon => Fixed("WELCOME10", DiscountSource.Coupon, 10);
}
