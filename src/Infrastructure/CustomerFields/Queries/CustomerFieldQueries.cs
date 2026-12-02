using CustomerFields.Application.Interfaces;
using CustomerFields.Application.Queries;
using Infrastructure.CustomerFields.Persistence;
using Infrastructure.CustomerFields.Persistence.Configurations;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.CustomerFields.Queries;

/// <summary>
/// The read side: projections straight into DTOs, with no tracking and no aggregates. A few small queries
/// joined in memory, instead of one query that SQL Server would return as many repeated rows.
/// </summary>
public sealed class CustomerFieldQueries(CustomerFieldsDbContext db) : ICustomerFieldQueries
{
    public async Task<IReadOnlyList<CustomerFieldDto>> ListFieldsAsync(CancellationToken cancellationToken)
    {
        var fields = await db.CustomerFields
            .AsNoTracking()
            .OrderBy(field => field.Name)
            .Select(field => new { field.Id, field.Name, field.Type, field.IsActive })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var options = await OptionsByFieldAsync(ofActiveFieldsOnly: false, cancellationToken).ConfigureAwait(false);

        return fields
            .Select(field => new CustomerFieldDto(
                field.Id, field.Name, field.Type, field.IsActive, options[field.Id].Select(option => option.ToDto()).ToList()))
            .ToList();
    }

    public async Task<CustomerFieldDto?> GetFieldAsync(Guid fieldId, CancellationToken cancellationToken)
    {
        var field = await db.CustomerFields
            .AsNoTracking()
            .Where(field => field.Id == fieldId)
            .Select(field => new { field.Id, field.Name, field.Type, field.IsActive })
            .SingleOrDefaultAsync(cancellationToken)
            .ConfigureAwait(false);
        if (field is null)
        {
            return null;
        }

        var options = await db.FieldOptions
            .AsNoTracking()
            .Where(option => EF.Property<Guid>(option, FieldOptionConfiguration.FieldId) == fieldId)
            .OrderBy(option => option.SortOrder)
            .Select(option => new FieldOptionDto(option.Id, option.Label, option.SortOrder, option.IsActive))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return new CustomerFieldDto(field.Id, field.Name, field.Type, field.IsActive, options);
    }

    public async Task<IReadOnlyList<ProfileFieldDto>> GetProfileAsync(Guid customerId, CancellationToken cancellationToken)
    {
        var fields = await db.CustomerFields
            .AsNoTracking()
            .Where(field => field.IsActive)
            .OrderBy(field => field.Name)
            .Select(field => new { field.Id, field.Name, field.Type })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        var values = await db.CustomerFieldValues
            .AsNoTracking()
            .Where(value => value.CustomerId == customerId)
            .Select(value => new { value.FieldId, value.Value.Text, value.Value.OptionId })
            .ToDictionaryAsync(value => value.FieldId, cancellationToken)
            .ConfigureAwait(false);

        var options = await OptionsByFieldAsync(ofActiveFieldsOnly: true, cancellationToken).ConfigureAwait(false);

        return fields
            .Select(field =>
            {
                values.TryGetValue(field.Id, out var value);
                var fieldOptions = options[field.Id].ToList();

                // The chosen option's label even if it was deactivated since; the dropdown offers only active ones
                var chosenLabel = fieldOptions.Find(option => option.Id == value?.OptionId)?.Label;

                return new ProfileFieldDto(
                    field.Id, field.Name, field.Type, value?.Text, value?.OptionId, chosenLabel,
                    fieldOptions.Where(option => option.IsActive).Select(option => option.ToDto()).ToList());
            })
            .ToList();
    }

    public async Task<IReadOnlyList<ValueChangeDto>?> GetHistoryAsync(Guid customerId, Guid fieldId, CancellationToken cancellationToken)
    {
        if (!await db.CustomerFields.AnyAsync(field => field.Id == fieldId, cancellationToken).ConfigureAwait(false))
        {
            return null;
        }

        // In the order the changes were saved: the identity key, not ChangedAt, which two changes can share
        return await db.CustomerFieldValueChanges
            .AsNoTracking()
            .Where(change => EF.Property<Guid>(change, CustomerFieldValueChangeConfiguration.CustomerId) == customerId
                && EF.Property<Guid>(change, CustomerFieldValueChangeConfiguration.FieldId) == fieldId)
            .OrderBy(change => EF.Property<long>(change, CustomerFieldValueChangeConfiguration.Id))
            .Select(change => new ValueChangeDto(change.OldValue, change.NewValue, change.ChangedAt))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    /// <summary>
    /// The options of the tenant's fields, each field's in display order. The option ids are random Guids,
    /// so without the ORDER BY the database would return them in no useful order.
    /// </summary>
    private async Task<ILookup<Guid, OptionRow>> OptionsByFieldAsync(bool ofActiveFieldsOnly, CancellationToken cancellationToken)
    {
        var query = db.FieldOptions.AsNoTracking();
        if (ofActiveFieldsOnly)
        {
            query = query.Where(option => db.CustomerFields.Any(field =>
                field.Id == EF.Property<Guid>(option, FieldOptionConfiguration.FieldId) && field.IsActive));
        }

        var rows = await query
            .OrderBy(option => option.SortOrder)
            .Select(option => new OptionRow(
                EF.Property<Guid>(option, FieldOptionConfiguration.FieldId), option.Id, option.Label, option.SortOrder, option.IsActive))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return rows.ToLookup(row => row.FieldId);
    }

    private sealed record OptionRow(Guid FieldId, Guid Id, string Label, int SortOrder, bool IsActive)
    {
        public FieldOptionDto ToDto() => new(Id, Label, SortOrder, IsActive);
    }
}
