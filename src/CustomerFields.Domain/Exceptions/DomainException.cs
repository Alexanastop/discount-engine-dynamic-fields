namespace CustomerFields.Domain.Exceptions;

/// <summary>
/// A business rule of the customer fields domain was broken. The API maps it to 422 Unprocessable Entity.
/// Request validation happens in the API (400); anything else, such as a value checked against the wrong
/// field, is a programming error and a 500.
/// </summary>
/// <remarks>
/// Each bounded context has its own base exception, so neither domain depends on the other.
/// </remarks>
public abstract class DomainException : Exception
{
    protected DomainException(string message)
        : base(message)
    {
    }
}
