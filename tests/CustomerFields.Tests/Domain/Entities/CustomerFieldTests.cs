namespace CustomerFields.Tests.Domain.Entities;

public class CustomerFieldTests
{
    [Fact]
    public void Create_Textbox_IsAnActiveTextboxField()
    {
        var field = CustomerField.Create("Notes", FieldType.Textbox, []);

        Assert.IsType<TextboxField>(field);
        Assert.NotEqual(Guid.Empty, field.Id);
        Assert.Equal("Notes", field.Name);
        Assert.Equal(FieldType.Textbox, field.Type);
        Assert.True(field.IsActive);
    }

    [Fact]
    public void Create_Dropdown_IsADropdownFieldWithItsOptions()
    {
        var field = Assert.IsType<DropdownField>(CustomerField.Create("Segment", FieldType.Dropdown, ["Retail", "Wholesale"]));

        Assert.Equal(FieldType.Dropdown, field.Type);
        Assert.Equal(2, field.Options.Count);
    }

    [Fact]
    public void Create_UnknownType_Throws() =>
        Assert.Throws<InvalidFieldDefinitionException>(() => CustomerField.Create("Segment", (FieldType)99, []));

    [Fact]
    public void Create_TextboxWithOptions_Throws() =>
        Assert.Throws<InvalidFieldDefinitionException>(() => CustomerField.Create("Notes", FieldType.Textbox, ["Retail"]));

    [Fact]
    public void Create_TrimsTheName() =>
        Assert.Equal("Notes", TextboxField.Create("  Notes ").Name);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankName_Throws(string? name) =>
        Assert.Throws<InvalidFieldDefinitionException>(() => TextboxField.Create(name!));

    [Fact]
    public void Create_NameOfMaxLength_IsAccepted() =>
        Assert.Equal(CustomerField.MaxNameLength, TextboxField.Create(new string('x', CustomerField.MaxNameLength)).Name.Length);

    [Fact]
    public void Create_NameTooLong_Throws() =>
        Assert.Throws<InvalidFieldDefinitionException>(() => TextboxField.Create(new string('x', CustomerField.MaxNameLength + 1)));

    [Fact]
    public void Deactivate_MakesTheFieldInactive_AndAgainDoesNothing()
    {
        var notes = Notes();

        notes.Deactivate();
        notes.Deactivate();

        Assert.False(notes.IsActive);
    }
}
