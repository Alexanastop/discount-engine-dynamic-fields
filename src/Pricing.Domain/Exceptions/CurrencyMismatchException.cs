namespace Pricing.Domain.Exceptions;

/// <summary>Two amounts in different currencies were combined, for example a USD coupon on a EUR order.</summary>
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
