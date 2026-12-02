using CustomerFields.Domain.ValueObjects;

namespace CustomerFields.Application.Queries;

/// <summary>One field on a customer's profile, with the customer's value.</summary>
/// <param name="Text">The value of a textbox; null when empty, and for a dropdown.</param>
/// <param name="OptionId">The chosen option of a dropdown; null when empty, and for a textbox.</param>
/// <param name="OptionLabel">The label of the chosen option, even if the option was deactivated since.</param>
/// <param name="Options">The options a dropdown offers now (active only), in display order; empty for a textbox.</param>
public sealed record ProfileFieldDto(
    Guid FieldId,
    string Name,
    FieldType Type,
    string? Text,
    Guid? OptionId,
    string? OptionLabel,
    IReadOnlyList<FieldOptionDto> Options);
