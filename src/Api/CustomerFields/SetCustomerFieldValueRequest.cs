using CustomerFields.Application.Commands.SetCustomerFieldValue;

namespace Api.CustomerFields;

/// <summary>
/// The body of <c>PUT /api/customers/{customerId}/fields/{fieldId}</c>: a text for a textbox, an option for a
/// dropdown, or neither to clear the value. The field decides what it accepts: the wrong kind is a 422.
/// </summary>
public sealed class SetCustomerFieldValueRequest
{
    /// <summary>The value of a textbox. A blank text clears it.</summary>
    public string? Text { get; init; }

    /// <summary>The chosen option of a dropdown, one of the ids its definition returns.</summary>
    public Guid? OptionId { get; init; }

    public SetCustomerFieldValueCommand ToCommand(Guid customerId, Guid fieldId) => new(customerId, fieldId, Text, OptionId);
}
