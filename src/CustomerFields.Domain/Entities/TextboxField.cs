using CustomerFields.Domain.Exceptions;
using CustomerFields.Domain.ValueObjects;

namespace CustomerFields.Domain.Entities;

/// <summary>A simple textbox: each customer's value is one text.</summary>
public sealed class TextboxField : CustomerField
{
    private TextboxField(Guid id, string name)
        : base(id, name, FieldType.Textbox)
    {
    }

    /// <summary>Creates an active textbox. The name is trimmed.</summary>
    /// <exception cref="InvalidFieldDefinitionException">The name is blank or too long.</exception>
    public static TextboxField Create(string name) => new(Guid.NewGuid(), ValidName(name));

    /// <summary>A blank text clears the field; an option id is an error.</summary>
    public override FieldValue ValueFrom(string? text, Guid? optionId) =>
        optionId is null
            ? FieldValue.OfText(text)
            : throw WrongKind();

    internal override void EnsureFits(FieldValue value)
    {
        if (value.Text is null)
        {
            throw WrongKind();
        }
    }

    internal override string Describe(FieldValue value) =>
        value.Text ?? throw new InvalidOperationException($"Textbox {Id} was given a value without text.");

    private InvalidFieldValueException WrongKind() =>
        new($"'{Name}' is a textbox: it takes a text, not an option.");
}
