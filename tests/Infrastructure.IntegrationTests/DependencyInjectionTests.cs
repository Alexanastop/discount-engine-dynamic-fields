using Infrastructure.Tenancy;
using Microsoft.Extensions.DependencyInjection;
using Pricing.Application;
using Pricing.Application.Interfaces;

namespace Infrastructure.IntegrationTests;

/// <summary>The real registrations resolve, with no captive dependencies (no database needed).</summary>
public class DependencyInjectionTests
{
    private const string NotOpened = "Server=localhost;Database=NotOpened;Trusted_Connection=True";

    [Fact]
    public void AddTenancyAndPricing_ResolveEverythingTheApiUses()
    {
        var services = new ServiceCollection()
            .AddTenancyInfrastructure(NotOpened)
            .AddPricingApplication()
            .AddPricingInfrastructure(NotOpened);

        // ValidateScopes catches a singleton that depends on a scoped DbContext
        using var provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true });
        using var scope = provider.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<CalculateDiscountsHandler>());
        Assert.Equal(3, scope.ServiceProvider.GetServices<IDiscountProvider>().Count());
        Assert.IsType<DatabaseTenantDirectory>(scope.ServiceProvider.GetRequiredService<ITenantDirectory>());

        // The filter sets the tenant on TenantContext; the DbContext reads it through ITenantContext
        Assert.Same(
            scope.ServiceProvider.GetRequiredService<TenantContext>(),
            scope.ServiceProvider.GetRequiredService<ITenantContext>());
    }
}
