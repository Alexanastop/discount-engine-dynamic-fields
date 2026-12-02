using CustomerFields.Application.Interfaces;
using CustomerFields.Domain.Entities;
using Infrastructure.CustomerFields.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.CustomerFields.Repositories;

/// <summary>Customers' values of the current tenant, with EF Core.</summary>
public sealed class CustomerFieldValueRepository(CustomerFieldsDbContext db) : ICustomerFieldValueRepository
{
    /// <remarks>
    /// No Include of the history: the value comes without its past changes, and EF inserts only the new
    /// ones that <see cref="CustomerFieldValue.Change"/> adds.
    /// </remarks>
    public Task<CustomerFieldValue?> FindAsync(Guid customerId, Guid fieldId, CancellationToken cancellationToken) =>
        db.CustomerFieldValues.SingleOrDefaultAsync(
            value => value.CustomerId == customerId && value.FieldId == fieldId, cancellationToken);

    public void Add(CustomerFieldValue value)
    {
        ArgumentNullException.ThrowIfNull(value);
        db.CustomerFieldValues.Add(value);
    }
}
