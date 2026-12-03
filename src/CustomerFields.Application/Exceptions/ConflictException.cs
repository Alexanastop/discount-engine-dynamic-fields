namespace CustomerFields.Application.Exceptions;

/// <summary>
/// The request conflicts with the current state: a field with the same name already exists, or someone
/// else changed the same value or the same field first. The API maps it to 409 Conflict, and the client can
/// reload and retry.
/// </summary>
/// <remarks>
/// Defined here, not in Infrastructure, so the application and the API never see EF Core's exceptions:
/// Infrastructure translates a concurrency conflict or a unique index violation into this.
/// </remarks>
public sealed class ConflictException : Exception
{
    public ConflictException(string message)
        : base(message)
    {
    }

    public ConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
