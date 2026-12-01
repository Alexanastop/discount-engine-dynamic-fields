using Microsoft.Extensions.DependencyInjection;
using Pricing.Application.Queries.CalculateDiscounts;

namespace Pricing.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the pricing use cases. Scoped, because the providers they use depend on a DbContext.
    /// The providers themselves are registered by Infrastructure.
    /// </summary>
    public static IServiceCollection AddPricingApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<CalculateDiscountsHandler>();
        return services;
    }
}
