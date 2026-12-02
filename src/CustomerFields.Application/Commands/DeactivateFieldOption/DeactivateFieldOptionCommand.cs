namespace CustomerFields.Application.Commands.DeactivateFieldOption;

/// <summary>
/// Stop offering one option of a dropdown, instead of deleting it: customers who have it keep it.
/// </summary>
public sealed record DeactivateFieldOptionCommand(Guid FieldId, Guid OptionId);
