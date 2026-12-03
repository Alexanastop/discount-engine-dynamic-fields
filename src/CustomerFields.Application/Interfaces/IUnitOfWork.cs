using CustomerFields.Application.Exceptions;

namespace CustomerFields.Application.Interfaces;

/// <summary>
/// Saves everything the repositories loaded or added, in one transaction: a new value and its transition
/// are saved together or not at all.
/// </summary>
public interface IUnitOfWork
{
    /// <exception cref="ConflictException">
    /// Someone else changed the same value or the same field first, or a field with the same name was added
    /// in the meantime.
    /// </exception>
    Task SaveChangesAsync(CancellationToken cancellationToken);
}
