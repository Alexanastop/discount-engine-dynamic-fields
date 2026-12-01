namespace CustomerFields.Domain.Entities;

/// <summary>
/// One choice of a dropdown field, part of the <see cref="DropdownField"/> aggregate. Never deleted:
/// an option nobody should pick any more is deactivated, so the values that use it keep their meaning.
/// </summary>
public sealed class FieldOption
{
    /// <summary>The longest label an option can have.</summary>
    public const int MaxLabelLength = 100;

    internal FieldOption(Guid id, string label, int sortOrder)
    {
        Id = id;
        Label = label;
        SortOrder = sortOrder;
        IsActive = true;
    }

    public Guid Id { get; private set; }

    /// <summary>The text the dropdown shows, for example "Retail". Unique within its field, ignoring case.</summary>
    public string Label { get; private set; }

    /// <summary>The position in the dropdown, from 0, in the order the options were given.</summary>
    public int SortOrder { get; private set; }

    /// <summary>
    /// False once deactivated: it is no longer offered for new values, but the values that already use it
    /// stay, and the history still shows its label.
    /// </summary>
    public bool IsActive { get; private set; }

    internal void Deactivate() => IsActive = false;
}
