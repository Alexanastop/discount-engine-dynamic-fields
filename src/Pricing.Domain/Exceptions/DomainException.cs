namespace Pricing.Domain.Exceptions;

/// <summary>
/// A business rule of the pricing domain was broken. The API maps it to 422 Unprocessable Entity.
/// Request validation happens in the API (400); anything else, including an argument error caused by
/// bad stored data, is a 500.
/// </summary>
public abstract class DomainException : Exception
{
    protected DomainException(string message)
        : base(message)
    {
    }
}
