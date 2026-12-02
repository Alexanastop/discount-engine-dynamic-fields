using CustomerFields.Domain.Entities;

namespace CustomerFields.Application.Interfaces;

/// <summary>
/// Loads and adds field definitions: the write side, which works with the domain's aggregates.
/// Infrastructure implements it, for the current tenant only.
/// </summary>
public interface ICustomerFieldRepository
{
    /// <summary>
    /// The field with this id, or null. A dropdown always comes with all its options, active or not,
    /// because its rules need them.
    /// </summary>
    Task<CustomerField?> FindAsync(Guid fieldId, CancellationToken cancellationToken);

    /// <summary>Whether a field already has this name, ignoring case.</summary>
    Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken);

    /// <summary>Adds a new field; <see cref="IUnitOfWork.SaveChangesAsync"/> saves it.</summary>
    void Add(CustomerField field);
}
