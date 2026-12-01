namespace Infrastructure.Tenancy.Persistence.Models;

/// <summary>A tenant that may use the service. Only active tenants get past the tenant check.</summary>
/// <remarks>
/// The natural place for per-tenant settings later, for example which discount engine a tenant uses
/// during the strangler migration, or a dedicated connection string for a tenant that is split out.
/// </remarks>
public sealed class Tenant
{
    public Guid Id { get; set; }

    public required string Name { get; set; }

    /// <summary>False for a suspended tenant: it is known, but may not use the service.</summary>
    public bool IsActive { get; set; }
}
