using Microsoft.Extensions.DependencyInjection;
using Pricing.Application;
using Pricing.Application.Interfaces;

namespace Infrastructure.IntegrationTests;

/// <summary>The real registrations resolve, with no captive dependencies (no database needed).</summary>
public class DependencyInjectionTests
{
    [Fact]
    public void AddPricing_ResolvesTheHandlerAndTheThreeProviders()
    {
        var services = new ServiceCollection()
            .AddPricingApplication()
            .AddPricingInfrastructure("Server=localhost;Database=NotOpened;Trusted_Connection=True");

        // ValidateScopes catches a singleton that depends on the scoped DbContext
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<CalculateDiscountsHandler>());
        Assert.Equal(3, scope.ServiceProvider.GetServices<IDiscountProvider>().Count());
    }
}
