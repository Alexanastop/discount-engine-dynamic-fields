namespace CustomerFields.Tests.Domain.Entities;

// How a request's raw input (a text, an option id, or neither) becomes a value for each type of field
public class ValueFromTests
{
    [Fact]
    public void Textbox_Text_IsATrimmedText() =>
        Assert.Equal(FieldValue.OfText("Key account"), Notes().ValueFrom(" Key account ", optionId: null));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Textbox_NoOrBlankText_Clears(string? text) =>
        Assert.Equal(FieldValue.Empty, Notes().ValueFrom(text, optionId: null));

    [Fact]
    public void Textbox_OptionId_Throws() =>
        Assert.Throws<InvalidFieldValueException>(() => Notes().ValueFrom(text: null, Guid.NewGuid()));

    [Fact]
    public void Dropdown_OptionId_IsThatOption()
    {
        var segment = Segment();

        Assert.Equal(segment.Pick("Retail"), segment.ValueFrom(text: null, segment.OptionId("Retail")));
    }

    // A client's input must never become a 500: an empty id is just an option that doesn't exist
    [Fact]
    public void Dropdown_EmptyOptionId_Throws() =>
        Assert.Throws<InvalidFieldValueException>(() => Segment().ValueFrom(text: null, Guid.Empty));

    [Fact]
    public void Dropdown_Neither_Clears() =>
        Assert.Equal(FieldValue.Empty, Segment().ValueFrom(text: null, optionId: null));

    // A text sent to a dropdown is a client mistake: clearing the customer's choice would hide it
    [Theory]
    [InlineData("Retail")]
    [InlineData("")]
    [InlineData("   ")]
    public void Dropdown_AnyText_EvenBlank_Throws(string text) =>
        Assert.Throws<InvalidFieldValueException>(() => Segment().ValueFrom(text, optionId: null));

    [Fact]
    public void Dropdown_TextAndOptionId_Throws()
    {
        var segment = Segment();

        Assert.Throws<InvalidFieldValueException>(() => segment.ValueFrom("Retail", segment.OptionId("Retail")));
    }
}
