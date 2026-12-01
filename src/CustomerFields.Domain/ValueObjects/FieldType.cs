namespace CustomerFields.Domain.ValueObjects;

/// <summary>
/// The control a field shows on the customer profile, as the brief names them. Fixed once the field is
/// created; each type is its own class of field.
/// </summary>
public enum FieldType
{
    /// <summary>A simple textbox: the value is one text.</summary>
    Textbox = 1,

    /// <summary>A dropdown: the value is one of its options (one, not several: see the README assumptions).</summary>
    Dropdown = 2,
}
