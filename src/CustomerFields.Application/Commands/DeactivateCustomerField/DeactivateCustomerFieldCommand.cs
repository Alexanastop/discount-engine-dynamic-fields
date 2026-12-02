namespace CustomerFields.Application.Commands.DeactivateCustomerField;

/// <summary>
/// Stop a field from accepting changes, instead of deleting it: its values and their history stay.
/// </summary>
public sealed record DeactivateCustomerFieldCommand(Guid FieldId);
