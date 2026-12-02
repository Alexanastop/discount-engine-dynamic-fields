using CustomerFields.Domain.Entities;

namespace CustomerFields.Application.Queries;

/// <summary>One transition of a customer's value, as the history shows it.</summary>
/// <param name="OldValue">The value before, as it was shown then; null if there was none.</param>
/// <param name="NewValue">The value after; null if it was cleared.</param>
/// <param name="ChangedAt">When the change happened, in UTC.</param>
public sealed record ValueChangeDto(string? OldValue, string? NewValue, DateTimeOffset ChangedAt)
{
    public static ValueChangeDto From(CustomerFieldValueChange change)
    {
        ArgumentNullException.ThrowIfNull(change);
        return new ValueChangeDto(change.OldValue, change.NewValue, change.ChangedAt);
    }
}
