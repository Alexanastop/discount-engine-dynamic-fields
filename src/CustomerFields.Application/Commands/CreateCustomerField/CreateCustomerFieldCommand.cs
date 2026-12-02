using CustomerFields.Domain.ValueObjects;

namespace CustomerFields.Application.Commands.CreateCustomerField;

/// <summary>Create a field that appears on every customer's profile.</summary>
/// <param name="Name">The name shown on the profile, for example "Segment".</param>
/// <param name="Type">A textbox or a dropdown.</param>
/// <param name="OptionLabels">The options of a dropdown, in display order; empty for a textbox.</param>
public sealed record CreateCustomerFieldCommand(string Name, FieldType Type, IReadOnlyList<string> OptionLabels);
