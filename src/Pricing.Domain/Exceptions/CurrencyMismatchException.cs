namespace Pricing.Domain.Exceptions;

/// <summary>
/// Two amounts in different currencies were combined, for example a fixed price list discount in USD
/// on a EUR order: a configuration error that should surface. (Fixed coupons and promotions in another
/// currency are skipped before they get here: a coupon because the customer typed it, a promotion because it
/// applies to the tenant's orders in every currency.)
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
