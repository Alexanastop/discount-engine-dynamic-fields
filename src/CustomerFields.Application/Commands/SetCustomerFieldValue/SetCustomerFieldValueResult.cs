using CustomerFields.Application.Queries;

namespace CustomerFields.Application.Commands.SetCustomerFieldValue;

/// <summary>What setting a value did.</summary>
/// <param name="Change">
/// The transition recorded in the history, with its exact time; null when the value was already the same,
/// so nothing changed and nothing was recorded.
/// </param>
public sealed record SetCustomerFieldValueResult(ValueChangeDto? Change)
{
    public bool Changed => Change is not null;
}
