using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Pricing.Application.Queries.CalculateDiscounts;
using Pricing.Domain.ValueObjects;

namespace Api.Pricing;

/// <summary>
/// The body of <c>POST /api/pricing/discounts/calculate</c>. It is the API contract, kept apart from the
/// domain types, so the domain can change without breaking clients. The tenant comes from the
/// <c>X-Tenant-Id</c> header, not from the body.
/// </summary>
/// <remarks>
/// Properties are nullable so that a missing field fails validation with 400, instead of binding to
/// a default such as 0 or an empty Guid.
/// </remarks>
public sealed class CalculateDiscountsRequest : IValidatableObject
{
    public const int MaxCouponCodes = 5;
    public const int MaxCouponCodeLength = 50;

    /// <summary>
    /// Assumption: an order above one trillion is a mistake. It keeps the contract sane; the domain itself
    /// calculates correctly up to the largest decimal.
    /// </summary>
    public const decimal MaxAmount = 1_000_000_000_000m;

    /// <summary>The customer placing the order.</summary>
    [Required]
    public Guid? CustomerId { get; init; }

    /// <summary>The part of the order price that discounts may apply to, at most two decimals.</summary>
    [Required]
    public decimal? Amount { get; init; }

    /// <summary>A three-letter currency code in upper case, for example "EUR". Only its shape is checked.</summary>
    [Required]
    [RegularExpression("^[A-Z]{3}$", ErrorMessage = "Currency must be a three-letter code in upper case, for example \"EUR\".")]
    public string? Currency { get; init; }

    /// <summary>Coupon codes entered with the order, in the order the customer entered them. Optional.</summary>
    // {1} is the length of the attribute, so the message follows the constant
    [MaxLength(MaxCouponCodes, ErrorMessage = "At most {1} coupon codes are allowed.")]
    public IReadOnlyList<string>? CouponCodes { get; init; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (CustomerId == Guid.Empty)
        {
            yield return new ValidationResult("CustomerId cannot be empty.", [nameof(CustomerId)]);
        }

        if (Amount < 0)
        {
            yield return new ValidationResult("Amount cannot be negative.", [nameof(Amount)]);
        }
        else if (Amount > MaxAmount)
        {
            yield return new ValidationResult(
                $"Amount cannot be greater than {MaxAmount.ToString(CultureInfo.InvariantCulture)}.",
                [nameof(Amount)]);
        }
        else if (Amount is { } amount && amount != decimal.Round(amount, 2))
        {
            yield return new ValidationResult("Amount must have at most two decimals.", [nameof(Amount)]);
        }

        if (CouponCodes is not null
            && CouponCodes.Any(code => string.IsNullOrWhiteSpace(code) || code.Length > MaxCouponCodeLength))
        {
            yield return new ValidationResult(
                $"Each coupon code must be non-empty and at most {MaxCouponCodeLength} characters.",
                [nameof(CouponCodes)]);
        }
    }

    /// <summary>Builds the query. Call it only on a request that passed validation.</summary>
    public CalculateDiscountsQuery ToQuery(Guid tenantId) =>
        new(
            tenantId,
            CustomerId!.Value,
            new Money(Amount!.Value, Currency!),
            CouponCodes ?? []);
}
