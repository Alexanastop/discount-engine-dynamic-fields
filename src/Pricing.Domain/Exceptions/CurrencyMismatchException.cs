namespace Pricing.Domain.Exceptions;

/// <summary>
/// Two amounts in different currencies were combined, for example a fixed price list discount in USD
/// on a EUR order: a configuration error that should surface. (Coupons in another currency are
/// filtered out before they get here, because the customer typed them.)
/// </summary>
public sealed class CurrencyMismatchException : DomainException
{
    public CurrencyMismatchException(string expected, string actual)
        : base($"Currency mismatch: {expected} and {actual}.")
    {
        Expected = expected;
        Actual = actual;
    }

    public string Expected { get; }

    public string Actual { get; }
}
