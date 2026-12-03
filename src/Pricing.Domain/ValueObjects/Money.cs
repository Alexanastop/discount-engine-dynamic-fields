using System.Globalization;
using Pricing.Domain.Exceptions;

namespace Pricing.Domain.ValueObjects;

/// <summary>
/// An amount of money in whole cents, in one currency. Immutable and always valid: the amount is never
/// negative and has at most two decimals, and the currency is a three-letter code in upper case (the shape of
/// an ISO 4217 code; whether the code exists is not checked here).
/// Arithmetic between different currencies is rejected.
/// </summary>
/// <remarks>
/// A sealed class rather than a struct, because <c>default(Money)</c> on a struct would skip the
/// constructor and produce a value with no currency.
/// </remarks>
public sealed record Money
{
    private const int CentsDecimals = 2;

    public decimal Amount { get; }

    /// <summary>A three-letter currency code in upper case, for example "EUR".</summary>
    public string Currency { get; }

    public Money(decimal amount, string currency)
    {
        if (amount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Amount cannot be negative.");
        }

        if (amount != decimal.Round(amount, CentsDecimals))
        {
            throw new ArgumentOutOfRangeException(nameof(amount), amount, "Amount must be in whole cents (at most two decimals).");
        }

        var code = currency?.Trim().ToUpperInvariant();
        if (code is not { Length: 3 } || !code.All(char.IsAsciiLetterUpper))
        {
            throw new ArgumentException("Currency must be a three-letter code, for example \"EUR\".", nameof(currency));
        }

        // Exactly two decimals: decimal keeps its scale (10.0000 from the database, 100 from JSON),
        // and serializers write it as is. Adding 0.00m raises the scale to at least two, rounding lowers it to two.
        Amount = decimal.Round(amount + 0.00m, CentsDecimals);
        Currency = code;
    }

    /// <summary>Creates money from an unrounded amount, such as a percentage of a price. A half cent rounds away from zero.</summary>
    public static Money RoundedToCents(decimal amount, string currency) =>
        new(Math.Round(amount, CentsDecimals, MidpointRounding.AwayFromZero), currency);

    public static Money Zero(string currency) => new(0m, currency);

    public bool IsZero => Amount == 0m;

    /// <exception cref="CurrencyMismatchException">The currencies differ.</exception>
    /// <exception cref="NegativeMoneyException">The result would be below zero.</exception>
    public Money Subtract(Money other)
    {
        EnsureSameCurrency(other);

        var result = Amount - other.Amount;
        if (result < 0)
        {
            throw new NegativeMoneyException(this, other);
        }

        return new Money(result, Currency);
    }

    /// <summary>Returns the smaller of the two amounts.</summary>
    /// <exception cref="CurrencyMismatchException">The currencies differ.</exception>
    public Money Min(Money other)
    {
        EnsureSameCurrency(other);
        return Amount <= other.Amount ? this : other;
    }

    public override string ToString() =>
        string.Create(CultureInfo.InvariantCulture, $"{Amount:0.00} {Currency}");

    private void EnsureSameCurrency(Money other)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (other.Currency != Currency)
        {
            throw new CurrencyMismatchException(Currency, other.Currency);
        }
    }
}
