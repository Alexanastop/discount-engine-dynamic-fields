namespace Infrastructure.Tenancy;

/// <summary>Answers whether a tenant may use the service, before any of its data is read.</summary>
public interface ITenantDirectory
{
    /// <summary>True only for a known, active tenant. An unknown and a suspended tenant look the same.</summary>
    Task<bool> IsActiveAsync(Guid tenantId, CancellationToken cancellationToken);
}
