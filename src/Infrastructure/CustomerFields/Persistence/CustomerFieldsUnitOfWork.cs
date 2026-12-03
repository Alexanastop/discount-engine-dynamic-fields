using CustomerFields.Application.Exceptions;
using CustomerFields.Application.Interfaces;
using CustomerFields.Domain.Entities;
using CustomerFields.Domain.Exceptions;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.CustomerFields.Persistence;

/// <summary>
/// Saves the repositories' changes in one transaction, and turns the database's conflicts into the
/// application's exceptions, so nothing above Infrastructure sees EF Core.
/// </summary>
public sealed class CustomerFieldsUnitOfWork(CustomerFieldsDbContext db) : IUnitOfWork
{
    // SQL Server's errors for a duplicate in a unique index and in a primary key or unique constraint
    private const int DuplicateInUniqueIndex = 2601;
    private const int DuplicateInUniqueConstraint = 2627;

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbUpdateConcurrencyException ex) when (ex.Entries.Any(entry => entry.Entity is CustomerField))
        {
            // The field's rowversion changed since it was loaded: another change to the field or its options
            throw new ConflictException("Someone else changed this field at the same time. Reload it and try again.", ex);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            // The value's rowversion changed since it was loaded
            throw new ConflictException("Someone else changed this value at the same time. Reload it and try again.", ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: DuplicateInUniqueIndex or DuplicateInUniqueConstraint } sql)
        {
            // SQL Server names the index or key in the message; each one means something different
            if (sql.Message.Contains("IX_CustomerFields_TenantId_Name", StringComparison.Ordinal))
            {
                throw new ConflictException("A field with the same name was added at the same time.", ex);
            }

            if (sql.Message.Contains("PK_CustomerFieldValues", StringComparison.Ordinal))
            {
                throw new ConflictException("Someone else set this value at the same time. Reload it and try again.", ex);
            }

            // The domain compares labels ignoring case; the column's collation can also equate other spellings,
            // such as "ß" and "ss". It is the definition that is wrong, so a 422, not a conflict.
            if (sql.Message.Contains("IX_FieldOptions_TenantId_FieldId_Label", StringComparison.Ordinal))
            {
                throw new InvalidFieldDefinitionException("Two options of the dropdown have labels that the database treats as the same.");
            }

            throw;
        }
    }
}
