using CustomerFields.Application.Queries;

namespace CustomerFields.Application.Interfaces;

/// <summary>
/// The read side (CQRS): answers straight from the database into DTOs, without loading the domain's
/// aggregates, because reading changes nothing and needs no rules. Infrastructure implements it, for the
/// current tenant only.
/// </summary>
public interface ICustomerFieldQueries
{
    /// <summary>Every field, active or not, by name, each with all its options in display order.</summary>
    Task<IReadOnlyList<CustomerFieldDto>> ListFieldsAsync(CancellationToken cancellationToken);

    /// <summary>One field, active or not, with all its options in display order; null if there is no such field.</summary>
    Task<CustomerFieldDto?> GetFieldAsync(Guid fieldId, CancellationToken cancellationToken);

    /// <summary>
    /// A customer's profile: every active field, by name, with the customer's value or none. Customers live
    /// in the ERP, so the id isn't checked: a customer with no values gets every field empty.
    /// </summary>
    Task<IReadOnlyList<ProfileFieldDto>> GetProfileAsync(Guid customerId, CancellationToken cancellationToken);

    /// <summary>
    /// The changes of a customer's value in a field, oldest first, in the order they were recorded.
    /// Empty if the value was never set; null if there is no such field.
    /// </summary>
    Task<IReadOnlyList<ValueChangeDto>?> GetHistoryAsync(Guid customerId, Guid fieldId, CancellationToken cancellationToken);
}
