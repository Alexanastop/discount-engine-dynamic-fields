using CustomerFields.Domain.Exceptions;
using CustomerFields.Domain.ValueObjects;

namespace CustomerFields.Domain.Entities;

/// <summary>A dropdown: each customer's value is one of its options (one, not several).</summary>
public sealed class DropdownField : CustomerField
{
    /// <summary>The most options a dropdown can have: a sanity limit, not a rule of the brief.</summary>
    public const int MaxOptions = 50;

    private readonly List<FieldOption> _options = [];

    private DropdownField(Guid id, string name)
        : base(id, name, FieldType.Dropdown)
    {
    }

    /// <summary>
    /// The options, in no particular order (<see cref="FieldOption.SortOrder"/> is the display order).
    /// The rules need them, so a dropdown is always loaded with its options.
    /// </summary>
    public IReadOnlyCollection<FieldOption> Options => _options.AsReadOnly();

    /// <summary>Creates an active dropdown. The name and the labels are trimmed.</summary>
    /// <param name="name">The name shown on the profile.</param>
    /// <param name="optionLabels">The options, in display order.</param>
    /// <exception cref="InvalidFieldDefinitionException">
    /// The name is blank or too long, or there are no options, too many, a blank or too long label,
    /// or the same label twice (ignoring case).
    /// </exception>
    public static DropdownField Create(string name, IEnumerable<string> optionLabels)
    {
        ArgumentNullException.ThrowIfNull(optionLabels);

        var validName = ValidName(name);
        var labels = optionLabels.Select(label => label?.Trim() ?? string.Empty).ToList();
        EnsureValidOptions(labels);

        var field = new DropdownField(Guid.NewGuid(), validName);
        for (var i = 0; i < labels.Count; i++)
        {
            field._options.Add(new FieldOption(Guid.NewGuid(), labels[i], sortOrder: i));
        }

        return field;
    }

    /// <summary>The option with this id, active or not; null if the dropdown has no such option.</summary>
    public FieldOption? FindOption(Guid optionId) => _options.Find(option => option.Id == optionId);

    /// <summary>
    /// Stops offering one option for new values; customers who have it keep it.
    /// Deactivating it again does nothing.
    /// </summary>
    /// <exception cref="ArgumentException">The dropdown has no such option.</exception>
    /// <exception cref="InvalidFieldDefinitionException">It is the last active option.</exception>
    public void DeactivateOption(Guid optionId)
    {
        var option = FindOption(optionId)
            ?? throw new ArgumentException($"The field '{Name}' has no option {optionId}.", nameof(optionId));

        if (!option.IsActive)
        {
            return;
        }

        // A dropdown without active options could never take a new value: deactivating the field says that.
        if (_options.Count(o => o.IsActive) == 1)
        {
            throw new InvalidFieldDefinitionException(
                $"'{option.Label}' is the last active option of '{Name}'. Deactivate the field instead.");
        }

        option.Deactivate();
    }

    /// <summary>
    /// No option id clears the field; any text, even a blank one, is an error, and so is an empty id
    /// (no option has it), so a client's input never becomes a 500.
    /// </summary>
    public override FieldValue ValueFrom(string? text, Guid? optionId)
    {
        if (text is not null)
        {
            throw WrongKind();
        }

        return optionId switch
        {
            null => FieldValue.Empty,
            { } id when id == Guid.Empty => throw NoSuchOption(id),
            { } id => FieldValue.OfOption(id),
        };
    }

    internal override void EnsureFits(FieldValue value)
    {
        if (value.OptionId is not { } optionId)
        {
            throw WrongKind();
        }

        var option = FindOption(optionId) ?? throw NoSuchOption(optionId);

        if (!option.IsActive)
        {
            throw new InvalidFieldValueException($"The option '{option.Label}' of '{Name}' is inactive.");
        }
    }

    internal override string Describe(FieldValue value) =>
        value.OptionId is { } optionId && FindOption(optionId) is { } option
            ? option.Label
            : throw new InvalidOperationException($"Dropdown {Id} has no option for the value {value}.");

    private InvalidFieldValueException WrongKind() =>
        new($"'{Name}' is a dropdown: it takes one of its options, not a text.");

    private InvalidFieldValueException NoSuchOption(Guid optionId) =>
        new($"'{Name}' has no option {optionId}.");

    private static void EnsureValidOptions(List<string> labels)
    {
        if (labels.Count == 0)
        {
            throw new InvalidFieldDefinitionException("A dropdown needs at least one option.");
        }

        if (labels.Count > MaxOptions)
        {
            throw new InvalidFieldDefinitionException($"A dropdown can have at most {MaxOptions} options.");
        }

        if (labels.Exists(string.IsNullOrEmpty))
        {
            throw new InvalidFieldDefinitionException("Every option needs a label.");
        }

        if (labels.Exists(label => label.Length > FieldOption.MaxLabelLength))
        {
            throw new InvalidFieldDefinitionException($"An option label can have at most {FieldOption.MaxLabelLength} characters.");
        }

        var duplicate = labels.GroupBy(label => label, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);
        if (duplicate is not null)
        {
            throw new InvalidFieldDefinitionException($"The option '{duplicate.Key}' appears more than once.");
        }
    }
}
