namespace CustomerFields.Domain.Entities;

/// <summary>
/// One transition between consecutive values of a customer's field, and the exact time it happened.
/// Immutable: the history is only ever appended to.
/// </summary>
/// <remarks>
/// The values are snapshots of what the user saw (the text, or the option's label), not ids, so a later
/// change to the definition doesn't rewrite the past, and reading the history needs no joins.
/// </remarks>
public sealed class CustomerFieldValueChange
{
    internal CustomerFieldValueChange(string? oldValue, string? newValue, DateTimeOffset changedAt)
    {
        OldValue = oldValue;
        NewValue = newValue;
        ChangedAt = changedAt.ToUniversalTime();
    }

    /// <summary>The value before the change; null if there was none.</summary>
    public string? OldValue { get; private set; }

    /// <summary>The value after the change; null if it was cleared.</summary>
    public string? NewValue { get; private set; }

    /// <summary>When the change happened, in UTC.</summary>
    public DateTimeOffset ChangedAt { get; private set; }
}
