using Pricing.Domain.Rules;

namespace Pricing.Domain.ValueObjects;

/// <summary>A discount the customer is entitled to, as found by a provider, before it is applied.</summary>
public sealed record EligibleDiscount
{
    /// <summary>The Discount Name shown in the breakdown, for example "Winter Promotion".</summary>
    public string Name { get; }

    /// <summary>Where it comes from; its priority decides when it is applied.</summary>
    public DiscountSource Source { get; }

    /// <summary>The Discount Type: a percentage or a fixed amount.</summary>
    public DiscountRule Rule { get; }

    public EligibleDiscount(string name, DiscountSource source, DiscountRule rule)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(rule);

        Name = name;
        Source = source;
        Rule = rule;
    }
}
