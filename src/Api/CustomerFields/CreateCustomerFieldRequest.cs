using System.ComponentModel.DataAnnotations;
using CustomerFields.Application.Commands.CreateCustomerField;
using CustomerFields.Domain.ValueObjects;

namespace Api.CustomerFields;

/// <summary>
/// The body of <c>POST /api/customer-fields</c>. The API checks only the shape (400); the definition's rules,
/// such as a dropdown needing options, are the domain's (422).
/// </summary>
/// <remarks>
/// Properties are nullable so that a missing one fails validation with 400, instead of binding to a default.
/// </remarks>
public sealed class CreateCustomerFieldRequest
{
    /// <summary>The name shown on every customer's profile, for example "Segment". Unique within the tenant.</summary>
    [Required]
    public string? Name { get; init; }

    /// <summary>"Textbox" or "Dropdown".</summary>
    [Required]
    public FieldType? Type { get; init; }

    /// <summary>The options of a dropdown, in display order. Leave it out for a textbox.</summary>
    public IReadOnlyList<string>? OptionLabels { get; init; }

    /// <summary>Builds the command. Call it only on a request that passed validation.</summary>
    public CreateCustomerFieldCommand ToCommand() => new(Name!, Type!.Value, OptionLabels ?? []);
}
