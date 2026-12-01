using CustomerFields.Domain.Exceptions;
using CustomerFields.Domain.ValueObjects;

namespace CustomerFields.Domain.Entities;

/// <summary>
/// A field the user added to the Customer entity, for example "Segment". Defined once, it appears on every
/// customer profile; each customer's value is a <see cref="CustomerFieldValue"/>. The aggregate root of a
/// definition: a <see cref="TextboxField"/> or a <see cref="DropdownField"/> with its options.
/// </summary>
/// <remarks>
/// Each type is its own class, because the types differ in rules and in data (only a dropdown has options).
/// The rules never switch on the type: the one switch is in <see cref="Create"/>, where a requested type
/// becomes a class, as <c>DiscountRuleFactory</c> does in the pricing context.
/// <para>
/// The name, type and options are fixed once created, because changing them would change the meaning of
/// values that already exist. The only change is deactivation, of the field or of one option, and it
/// replaces deletion: nothing new is accepted, but the values and their history stay.
/// Renaming and adding options are next steps.
/// </para>
/// </remarks>
public abstract class CustomerField
{
    /// <summary>The longest name a field can have.</summary>
    public const int MaxNameLength = 100;

    private protected CustomerField(Guid id, string name, FieldType type)
    {
        Id = id;
        Name = name;
        Type = type;
        IsActive = true;
    }

    public Guid Id { get; private set; }

    /// <summary>The name shown on the profile, for example "Segment".</summary>
    public string Name { get; private set; }

    /// <summary>The type, matching the class: <see cref="FieldType.Textbox"/> or <see cref="FieldType.Dropdown"/>.</summary>
    public FieldType Type { get; private set; }

    /// <summary>False once deactivated: its values can no longer change, but they and their history stay.</summary>
    public bool IsActive { get; private set; }

    /// <summary>Creates an active field of the requested type. The name and the labels are trimmed.</summary>
    /// <param name="name">The name shown on the profile.</param>
    /// <param name="type">A textbox or a dropdown.</param>
    /// <param name="optionLabels">The options of a dropdown, in display order; none for a textbox.</param>
    /// <exception cref="InvalidFieldDefinitionException">
    /// The type is unknown, a textbox has options, or the definition breaks a rule of its type.
    /// </exception>
    public static CustomerField Create(string name, FieldType type, IEnumerable<string> optionLabels)
    {
        ArgumentNullException.ThrowIfNull(optionLabels);

        return type switch
        {
            FieldType.Textbox => optionLabels.Any()
                ? throw new InvalidFieldDefinitionException("A textbox has no options.")
                : TextboxField.Create(name),
            FieldType.Dropdown => DropdownField.Create(name, optionLabels),
            _ => throw new InvalidFieldDefinitionException($"Unknown field type '{type}'."),
        };
    }

    /// <summary>
    /// Stops the field from accepting changes; its values and their history stay.
    /// Deactivating it again does nothing.
    /// </summary>
    public void Deactivate() => IsActive = false;

    /// <summary>
    /// Turns a request's input into a value for this field: a textbox takes a text, a dropdown an option id,
    /// and sending neither clears the field. Each field decides, so a text sent to a dropdown is an error,
    /// even a blank one, instead of quietly clearing the customer's choice.
    /// </summary>
    /// <exception cref="InvalidFieldValueException">The input is the wrong kind for this field, or too long.</exception>
    public abstract FieldValue ValueFrom(string? text, Guid? optionId);

    /// <summary>Checks that a value, which is not empty, fits this field.</summary>
    /// <exception cref="InvalidFieldValueException">It doesn't.</exception>
    internal abstract void EnsureFits(FieldValue value);

    /// <summary>A value, which is not empty, as the user sees it: the text, or the option's label.</summary>
    internal abstract string Describe(FieldValue value);

    /// <summary>The trimmed name.</summary>
    /// <exception cref="InvalidFieldDefinitionException">The name is blank or too long.</exception>
    protected static string ValidName(string name)
    {
        var trimmed = name?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            throw new InvalidFieldDefinitionException("A field needs a name.");
        }

        if (trimmed.Length > MaxNameLength)
        {
            throw new InvalidFieldDefinitionException($"A field name can have at most {MaxNameLength} characters.");
        }

        return trimmed;
    }
}
