using CustomerFields.Application.Commands.CreateCustomerField;
using CustomerFields.Application.Commands.DeactivateCustomerField;
using CustomerFields.Application.Commands.DeactivateFieldOption;
using CustomerFields.Application.Commands.SetCustomerFieldValue;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace CustomerFields.Application;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the customer fields use cases. Scoped, because the repositories they use depend on a
    /// DbContext. The repositories and the read side are registered by Infrastructure.
    /// </summary>
    public static IServiceCollection AddCustomerFieldsApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        // The system clock, unless something registered another TimeProvider first
        services.TryAddSingleton(TimeProvider.System);

        services.AddScoped<CreateCustomerFieldHandler>();
        services.AddScoped<SetCustomerFieldValueHandler>();
        services.AddScoped<DeactivateCustomerFieldHandler>();
        services.AddScoped<DeactivateFieldOptionHandler>();
        return services;
    }
}
