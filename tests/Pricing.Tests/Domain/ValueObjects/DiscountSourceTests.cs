namespace Pricing.Tests.Domain.ValueObjects;

public class DiscountSourceTests
{
    [Fact]
    public void Defaults_FollowTheBrief_PriceListThenPromotionThenCoupon()
    {
        Assert.True(DiscountSource.PriceList.Priority < DiscountSource.Promotion.Priority);
        Assert.True(DiscountSource.Promotion.Priority < DiscountSource.Coupon.Priority);
    }

    [Theory]
    [InlineData("")]
    [InlineData("  ")]
    public void Constructor_MissingName_Throws(string name) =>
        Assert.Throws<ArgumentException>(() => new DiscountSource(name, 1));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_PriorityNotPositive_Throws(int priority) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => new DiscountSource("LoyaltyPoints", priority));

    [Fact]
    public void Equality_IsByValue() =>
        Assert.Equal(DiscountSource.Coupon, new DiscountSource("Coupon", 3));
}
