using NSubstitute;

namespace Pricing.Tests.Application;

public class CalculateDiscountsHandlerTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task HandleAsync_AssignmentExample_Returns280_70()
    {
        // Providers registered in reverse order: the domain still applies Price List, Promotion, Coupon
        var handler = new CalculateDiscountsHandler([
            new FakeDiscountProvider(Welcome10Coupon),
            new FakeDiscountProvider(WinterPromotion),
            new FakeDiscountProvider(PartnerPriceList),
        ]);

        var result = await handler.HandleAsync(Query(340m, "WELCOME10"), Ct);

        Assert.Equal(["Partner Price List", "Winter Promotion", "WELCOME10"], result.Discounts.Select(d => d.Name));
        Assert.Equal(Eur(280.70m), result.FinalPrice);
    }

    [Fact]
    public async Task HandleAsync_CallsEveryProviderWithQueryAndToken()
    {
        var first = Substitute.For<IDiscountProvider>();
        var second = Substitute.For<IDiscountProvider>();
        first.GetEligibleDiscountsAsync(Arg.Any<CalculateDiscountsQuery>(), Arg.Any<CancellationToken>())
             .Returns(Task.FromResult<IReadOnlyList<EligibleDiscount>>([PartnerPriceList]));
        second.GetEligibleDiscountsAsync(Arg.Any<CalculateDiscountsQuery>(), Arg.Any<CancellationToken>())
              .Returns(Task.FromResult<IReadOnlyList<EligibleDiscount>>([]));
        var query = Query(340m);
        using var cts = new CancellationTokenSource();

        await new CalculateDiscountsHandler([first, second]).HandleAsync(query, cts.Token);

        await first.Received(1).GetEligibleDiscountsAsync(query, cts.Token);
        await second.Received(1).GetEligibleDiscountsAsync(query, cts.Token);
    }

    [Fact]
    public async Task HandleAsync_ProviderThrows_ExceptionPropagates()
    {
        // A price without one of the customer's discounts would be wrong, so the calculation fails
        var failing = Substitute.For<IDiscountProvider>();
        failing.GetEligibleDiscountsAsync(Arg.Any<CalculateDiscountsQuery>(), Arg.Any<CancellationToken>())
               .Returns<Task<IReadOnlyList<EligibleDiscount>>>(_ => throw new TimeoutException("Promotion service timed out."));
        var handler = new CalculateDiscountsHandler([new FakeDiscountProvider(PartnerPriceList), failing]);

        await Assert.ThrowsAsync<TimeoutException>(() => handler.HandleAsync(Query(340m), Ct));
    }

    [Fact]
    public async Task HandleAsync_NoProviders_ReturnsOriginalPrice()
    {
        var result = await new CalculateDiscountsHandler([]).HandleAsync(Query(340m), Ct);

        Assert.Empty(result.Discounts);
        Assert.Equal(Eur(340m), result.FinalPrice);
    }
}
