using CustomerFields.Domain.Entities;

namespace CustomerFields.Application.Queries;

/// <summary>One option of a dropdown.</summary>
/// <param name="SortOrder">The position in the dropdown, from 0.</param>
/// <param name="IsActive">False once deactivated: no longer offered, but customers who have it keep it.</param>
public sealed record FieldOptionDto(Guid Id, string Label, int SortOrder, bool IsActive)
{
    public static FieldOptionDto From(FieldOption option)
    {
        ArgumentNullException.ThrowIfNull(option);
        return new FieldOptionDto(option.Id, option.Label, option.SortOrder, option.IsActive);
    }
}
