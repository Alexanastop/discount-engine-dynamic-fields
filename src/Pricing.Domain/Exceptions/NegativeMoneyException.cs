using Pricing.Domain.ValueObjects;

namespace Pricing.Domain.Exceptions;

/// <summary>A subtraction would take an amount of money below zero.</summary>
public sealed class NegativeMoneyException : DomainException
{
    public NegativeMoneyException(Money from, Money subtracted)
        : base($"Subtracting {subtracted} from {from} would go below zero.")
    {
    }
}
