using System.ComponentModel.DataAnnotations;
using CustomerFields.Application.Commands.SetCustomerFieldValue;

namespace Api.CustomerFields;

/// <summary>
/// The body of <c>PUT /api/customers/{customerId}/fields/{fieldId}</c>: a text for a textbox, or an option for a
/// dropdown. The field decides what it accepts: the wrong kind is a 422.
/// </summary>
/// <remarks>
/// A PUT always sets a value: one without a text or an option is a 400, never a silent clear. In JavaScript,
/// <c>JSON.stringify({ text: undefined })</c> is <c>{}</c>, so a client bug would otherwise erase the customer's
/// value. Clearing is its own request, <c>DELETE</c> on the same path.
/// </remarks>
public sealed class SetCustomerFieldValueRequest : IValidatableObject
{
    /// <summary>The value of a textbox. It can't be blank: use DELETE to clear the value.</summary>
    public string? Text { get; init; }

    /// <summary>The chosen option of a dropdown, one of the ids its definition returns.</summary>
    public Guid? OptionId { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (string.IsNullOrWhiteSpace(Text) && OptionId is null)
        {
            yield return new ValidationResult(
                "Send a text or an option. To clear the value, use DELETE.", [nameof(Text), nameof(OptionId)]);
        }
    }

    /// <summary>Builds the command. Call it only on a request that passed validation.</summary>
    public SetCustomerFieldValueCommand ToCommand(Guid customerId, Guid fieldId) => new(customerId, fieldId, Text, OptionId);
}
