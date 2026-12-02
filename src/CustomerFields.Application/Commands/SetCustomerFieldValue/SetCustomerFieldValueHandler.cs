using CustomerFields.Application.Exceptions;
using CustomerFields.Application.Interfaces;
using CustomerFields.Application.Queries;
using CustomerFields.Domain.Entities;
using CustomerFields.Domain.Exceptions;

namespace CustomerFields.Application.Commands.SetCustomerFieldValue;

/// <summary>
/// Sets a customer's value in a field. The field turns the input into a value, the value checks it and
/// records the transition with the current time, and both are saved together.
/// </summary>
/// <remarks>
/// A value that was never set has no row: its first change creates it. Clearing a value that was never set
/// changes nothing, so no empty row is added. The time comes from <see cref="TimeProvider"/>, so tests can fix it.
/// </remarks>
public sealed class SetCustomerFieldValueHandler
{
    private readonly ICustomerFieldRepository _fields;
    private readonly ICustomerFieldValueRepository _values;
    private readonly IUnitOfWork _unitOfWork;
    private readonly TimeProvider _time;

    public SetCustomerFieldValueHandler(
        ICustomerFieldRepository fields,
        ICustomerFieldValueRepository values,
        IUnitOfWork unitOfWork,
        TimeProvider time)
    {
        ArgumentNullException.ThrowIfNull(fields);
        ArgumentNullException.ThrowIfNull(values);
        ArgumentNullException.ThrowIfNull(unitOfWork);
        ArgumentNullException.ThrowIfNull(time);

        _fields = fields;
        _values = values;
        _unitOfWork = unitOfWork;
        _time = time;
    }

    /// <returns>Null if there is no such field; otherwise what changed.</returns>
    /// <exception cref="InvalidFieldValueException">The input doesn't fit the field, or the field is inactive (422).</exception>
    /// <exception cref="ConflictException">Someone else changed the same value first (409).</exception>
    public async Task<SetCustomerFieldValueResult?> HandleAsync(SetCustomerFieldValueCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);

        var field = await _fields.FindAsync(command.FieldId, cancellationToken).ConfigureAwait(false);
        if (field is null)
        {
            return null;
        }

        var newValue = field.ValueFrom(command.Text, command.OptionId);

        var value = await _values.FindAsync(command.CustomerId, command.FieldId, cancellationToken).ConfigureAwait(false);
        var isFirst = value is null;
        value ??= CustomerFieldValue.Create(command.CustomerId, command.FieldId);

        if (!value.Change(field, newValue, _time.GetUtcNow()))
        {
            return new SetCustomerFieldValueResult(Change: null);
        }

        if (isFirst)
        {
            _values.Add(value);
        }

        await _unitOfWork.SaveChangesAsync(cancellationToken).ConfigureAwait(false);
        return new SetCustomerFieldValueResult(ValueChangeDto.From(value.History[^1]));
    }
}
