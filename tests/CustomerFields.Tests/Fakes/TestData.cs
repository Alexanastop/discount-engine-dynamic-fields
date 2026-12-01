namespace CustomerFields.Tests.Fakes;

/// <summary>Shorthands for the tests: a dropdown, a textbox, and two moments to change values at.</summary>
internal static class TestData
{
    public static readonly DateTimeOffset Monday = new(2026, 11, 30, 9, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset Tuesday = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);

    /// <summary>A dropdown with three options.</summary>
    public static DropdownField Segment() => DropdownField.Create("Segment", ["Retail", "Wholesale", "Public sector"]);

    /// <summary>A textbox.</summary>
    public static TextboxField Notes() => TextboxField.Create("Notes");

    public static Guid OptionId(this DropdownField field, string label) =>
        field.Options.Single(option => option.Label == label).Id;

    /// <summary>The value that picks the option with this label.</summary>
    public static FieldValue Pick(this DropdownField field, string label) => FieldValue.OfOption(field.OptionId(label));

    /// <summary>A new customer's empty value for the field.</summary>
    public static CustomerFieldValue EmptyValueOf(CustomerField field) => CustomerFieldValue.Create(Guid.NewGuid(), field.Id);
}
