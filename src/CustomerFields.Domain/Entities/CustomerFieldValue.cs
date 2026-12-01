using CustomerFields.Domain.Exceptions;
using CustomerFields.Domain.ValueObjects;

namespace CustomerFields.Domain.Entities;

/// <summary>
/// One customer's value in one field, with the history of its changes: the aggregate root that keeps the
/// two consistent. The value only changes through <see cref="Change"/>, which records the transition in
/// the same step, so there is never a change without a history entry.
/// </summary>
/// <remarks>
/// One aggregate per customer and field, not one per customer, so changes to different fields of the same
/// customer never conflict.
/// </remarks>
public sealed class CustomerFieldValue
{
    private readonly List<CustomerFieldValueChange> _history = [];

    private CustomerFieldValue(Guid customerId, Guid fieldId)
    {
        CustomerId = customerId;
        FieldId = fieldId;
        Value = FieldValue.Empty;
    }

    /// <summary>The customer, as the ERP identifies them; customers themselves live in the ERP.</summary>
    public Guid CustomerId { get; private set; }

    public Guid FieldId { get; private set; }

    public FieldValue Value { get; private set; }

    /// <summary>
    /// The transitions recorded by <see cref="Change"/>, oldest first. A value loaded to be changed comes
    /// without its past history, because no rule needs it, so then this holds only the new transitions;
    /// the full history is read with a query.
    /// </summary>
    public IReadOnlyList<CustomerFieldValueChange> History => _history.AsReadOnly();

    /// <summary>A customer's value for a field before its first change: empty, with no history.</summary>
    public static CustomerFieldValue Create(Guid customerId, Guid fieldId)
    {
        if (customerId == Guid.Empty)
        {
            throw new ArgumentException("A customer id cannot be empty.", nameof(customerId));
        }

        if (fieldId == Guid.Empty)
        {
            throw new ArgumentException("A field id cannot be empty.", nameof(fieldId));
        }

        return new CustomerFieldValue(customerId, fieldId);
    }

    /// <summary>
    /// Changes the value and records the transition, with the time it happened.
    /// Returns false, and records nothing, when the new value is the same as the current one.
    /// </summary>
    /// <param name="field">The definition of this value's field, to check the new value against.</param>
    /// <param name="newValue">The new value; <see cref="FieldValue.Empty"/> clears it.</param>
    /// <param name="now">When the change happens; stored in UTC.</param>
    /// <exception cref="InvalidFieldValueException">The field is inactive, or the new value doesn't fit it.</exception>
    public bool Change(CustomerField field, FieldValue newValue, DateTimeOffset now)
    {
        ArgumentNullException.ThrowIfNull(field);
        ArgumentNullException.ThrowIfNull(newValue);

        if (field.Id != FieldId)
        {
            throw new ArgumentException($"This value belongs to field {FieldId}, not {field.Id}.", nameof(field));
        }

        // First: sending the current value again is never an error, even for an inactive field or option.
        if (newValue == Value)
        {
            return false;
        }

        if (!field.IsActive)
        {
            throw new InvalidFieldValueException($"The field '{field.Name}' is inactive, so its values can no longer change.");
        }

        // Clearing fits every field; anything else, the field's own rules decide
        if (!newValue.IsEmpty)
        {
            field.EnsureFits(newValue);
        }

        _history.Add(new CustomerFieldValueChange(Describe(field, Value), Describe(field, newValue), now));
        Value = newValue;
        return true;
    }

    /// <summary>The value as the user sees it: the text, the option's label, or null for no value.</summary>
    private static string? Describe(CustomerField field, FieldValue value) =>
        value.IsEmpty ? null : field.Describe(value);
}
