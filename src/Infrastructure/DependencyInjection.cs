using CustomerFields.Application.Interfaces;
using Infrastructure.CustomerFields.Persistence;
using Infrastructure.CustomerFields.Queries;
using Infrastructure.CustomerFields.Repositories;
using Infrastructure.Pricing.Coupons;
using Infrastructure.Pricing.Persistence;
using Infrastructure.Pricing.Providers;
using Infrastructure.Tenancy;
using Infrastructure.Tenancy.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Pricing.Application.Interfaces;

namespace Infrastructure;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the current tenant of the request and the directory of tenants. Shared by every bounded
    /// context; the Api checks the tenant against the directory before any query runs.
    /// </summary>
    public static IServiceCollection AddTenancyInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.TryAddScoped<TenantContext>();
        services.TryAddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());

        services.AddDbContext<TenancyDbContext>(options => TenancyDbContext.ConfigureSqlServer(options, connectionString));
        services.AddScoped<ITenantDirectory, DatabaseTenantDirectory>();

        return services;
    }

    /// <summary>
    /// Registers the pricing database, the coupon service and the three discount providers.
    /// Everything that touches the DbContext is scoped: one instance per request.
    /// </summary>
    public static IServiceCollection AddPricingInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.TryAddSingleton(TimeProvider.System);
        services.TryAddScoped<TenantContext>();
        services.TryAddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());

        services.AddDbContext<PricingDbContext>(options => PricingDbContext.ConfigureSqlServer(options, connectionString));

        services.AddScoped<ICouponService, DatabaseCouponService>();

        // The order of registration doesn't matter: each discount carries its DiscountSource,
        // and the domain sorts by its priority.
        services.AddScoped<IDiscountProvider, PriceListDiscountProvider>();
        services.AddScoped<IDiscountProvider, PromotionDiscountProvider>();
        services.AddScoped<IDiscountProvider, CouponDiscountProvider>();

        return services;
    }

    /// <summary>
    /// Registers the customer fields database, its repositories and unit of work (the write side), and its
    /// queries (the read side). All scoped, so one request's handlers share one DbContext and one save.
    /// </summary>
    public static IServiceCollection AddCustomerFieldsInfrastructure(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.TryAddScoped<TenantContext>();
        services.TryAddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());

        services.AddDbContext<CustomerFieldsDbContext>(options => CustomerFieldsDbContext.ConfigureSqlServer(options, connectionString));

        services.AddScoped<ICustomerFieldRepository, CustomerFieldRepository>();
        services.AddScoped<ICustomerFieldValueRepository, CustomerFieldValueRepository>();
        services.AddScoped<IUnitOfWork, CustomerFieldsUnitOfWork>();
        services.AddScoped<ICustomerFieldQueries, CustomerFieldQueries>();

        return services;
    }
}
