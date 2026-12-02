using CustomerFields.Domain.Entities;

namespace CustomerFields.Application.Interfaces;

/// <summary>
/// Loads and adds customers' values: the write side. Infrastructure implements it, for the current tenant only.
/// </summary>
public interface ICustomerFieldValueRepository
{
    /// <summary>
    /// The customer's value in the field, or null if it was never set. It comes without its past history,
    /// because no rule needs it; the transitions that <see cref="CustomerFieldValue.Change"/> adds are saved.
    /// </summary>
    Task<CustomerFieldValue?> FindAsync(Guid customerId, Guid fieldId, CancellationToken cancellationToken);

    /// <summary>Adds a customer's first value in a field, with its first transition.</summary>
    void Add(CustomerFieldValue value);
}
