using CustomerFields.Application.Interfaces;
using CustomerFields.Domain.Entities;
using Infrastructure.CustomerFields.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.CustomerFields.Repositories;

/// <summary>Field definitions of the current tenant, with EF Core.</summary>
public sealed class CustomerFieldRepository(CustomerFieldsDbContext db) : ICustomerFieldRepository
{
    /// <remarks>A dropdown comes with all its options: the mapping includes them on every load.</remarks>
    public Task<CustomerField?> FindAsync(Guid fieldId, CancellationToken cancellationToken) =>
        db.CustomerFields.SingleOrDefaultAsync(field => field.Id == fieldId, cancellationToken);

    /// <remarks>
    /// An equality the database evaluates with the column's collation, which ignores case by default,
    /// as the unique index on the name does.
    /// </remarks>
    public Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken) =>
        db.CustomerFields.AnyAsync(field => field.Name == name, cancellationToken);

    public void Add(CustomerField field)
    {
        ArgumentNullException.ThrowIfNull(field);
        db.CustomerFields.Add(field);
    }
}
