namespace Infrastructure.Tenancy;

/// <summary>
/// The tenant of the current request. The API sets it once per request, and the DbContext
/// filters every query by it.
/// </summary>
public interface ITenantContext
{
    /// <summary>
    /// The current tenant. Throws when no tenant has been set, so a missing tenant fails loudly
    /// instead of silently reading the wrong data.
    /// </summary>
    Guid TenantId { get; }
}
