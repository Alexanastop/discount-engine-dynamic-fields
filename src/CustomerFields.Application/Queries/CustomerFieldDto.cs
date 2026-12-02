using CustomerFields.Domain.Entities;
using CustomerFields.Domain.ValueObjects;

namespace CustomerFields.Application.Queries;

/// <summary>A field definition.</summary>
/// <param name="IsActive">False once deactivated: its values can no longer change, but they stay.</param>
/// <param name="Options">The options of a dropdown, active or not, in display order; empty for a textbox.</param>
public sealed record CustomerFieldDto(Guid Id, string Name, FieldType Type, bool IsActive, IReadOnlyList<FieldOptionDto> Options)
{
    public static CustomerFieldDto From(CustomerField field)
    {
        ArgumentNullException.ThrowIfNull(field);

        // Only a dropdown has options
        IReadOnlyList<FieldOptionDto> options = field is DropdownField dropdown
            ? dropdown.Options.OrderBy(option => option.SortOrder).Select(FieldOptionDto.From).ToList()
            : [];

        return new CustomerFieldDto(field.Id, field.Name, field.Type, field.IsActive, options);
    }
}
