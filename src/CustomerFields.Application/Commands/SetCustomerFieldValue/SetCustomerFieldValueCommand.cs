namespace CustomerFields.Application.Commands.SetCustomerFieldValue;

/// <summary>
/// Set a customer's value in a field: a text for a textbox, an option for a dropdown, neither to clear it.
/// The field decides what it accepts (<see cref="Domain.Entities.CustomerField.ValueFrom"/>).
/// </summary>
/// <param name="CustomerId">The customer, as the ERP identifies them.</param>
public sealed record SetCustomerFieldValueCommand(Guid CustomerId, Guid FieldId, string? Text, Guid? OptionId);
