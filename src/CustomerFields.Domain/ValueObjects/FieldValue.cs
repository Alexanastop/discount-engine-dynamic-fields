using CustomerFields.Domain.Exceptions;

namespace CustomerFields.Domain.ValueObjects;

/// <summary>
/// What a customer has in a field: nothing, a text (textbox) or one option (dropdown).
/// Immutable and compared by value, so setting the same value again is not a change.
/// </summary>
/// <remarks>
/// It holds the option's id, not its label: the value points to the option, and the history keeps a
/// snapshot of the label.
/// <para>
/// Outside the domain a value is made only by <see cref="Entities.CustomerField.ValueFrom"/>, because only the field
/// knows which input it takes: that is why the factories are internal.
/// </para>
/// </remarks>
public sealed record FieldValue
{
    /// <summary>The longest text a textbox value can have.</summary>
    public const int MaxTextLength = 500;

    /// <summary>No value: never set, or cleared.</summary>
    public static readonly FieldValue Empty = new(text: null, optionId: null);

    private FieldValue(string? text, Guid? optionId)
    {
        Text = text;
        OptionId = optionId;
    }

    /// <summary>The text of a textbox value, trimmed; null for an option or no value.</summary>
    public string? Text { get; }

    /// <summary>The chosen option of a dropdown value; null for a text or no value.</summary>
    public Guid? OptionId { get; }

    public bool IsEmpty => Text is null && OptionId is null;

    /// <summary>A textbox value. A blank text is no value, so it clears the field.</summary>
    /// <exception cref="InvalidFieldValueException">The text is longer than <see cref="MaxTextLength"/>.</exception>
    internal static FieldValue OfText(string? text)
    {
        var trimmed = text?.Trim();
        if (string.IsNullOrEmpty(trimmed))
        {
            return Empty;
        }

        if (trimmed.Length > MaxTextLength)
        {
            throw new InvalidFieldValueException($"A text value can have at most {MaxTextLength} characters.");
        }

        return new FieldValue(trimmed, optionId: null);
    }

    /// <summary>A dropdown value: the id of one of the field's options.</summary>
    internal static FieldValue OfOption(Guid optionId)
    {
        if (optionId == Guid.Empty)
        {
            throw new ArgumentException("An option id cannot be empty.", nameof(optionId));
        }

        return new FieldValue(text: null, optionId);
    }
}
