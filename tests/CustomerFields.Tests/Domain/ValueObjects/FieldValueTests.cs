namespace CustomerFields.Tests.Domain.ValueObjects;

public class FieldValueTests
{
    [Fact]
    public void OfText_TrimsTheText() =>
        Assert.Equal("Key account", FieldValue.OfText("  Key account ").Text);

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void OfText_Blank_IsEmpty(string? text) =>
        Assert.Equal(FieldValue.Empty, FieldValue.OfText(text));

    [Fact]
    public void OfText_LongestText_IsAccepted() =>
        Assert.Equal(FieldValue.MaxTextLength, FieldValue.OfText(new string('x', FieldValue.MaxTextLength)).Text?.Length);

    [Fact]
    public void OfText_TooLong_Throws() =>
        Assert.Throws<InvalidFieldValueException>(() => FieldValue.OfText(new string('x', FieldValue.MaxTextLength + 1)));

    [Fact]
    public void OfOption_EmptyId_Throws() =>
        Assert.Throws<ArgumentException>(() => FieldValue.OfOption(Guid.Empty));

    [Fact]
    public void Empty_HasNeitherTextNorOption()
    {
        Assert.True(FieldValue.Empty.IsEmpty);
        Assert.Null(FieldValue.Empty.Text);
        Assert.Null(FieldValue.Empty.OptionId);
    }

    [Fact]
    public void Equality_IsByValue()
    {
        var optionId = Guid.NewGuid();

        Assert.Equal(FieldValue.OfOption(optionId), FieldValue.OfOption(optionId));
        Assert.Equal(FieldValue.OfText("Key account"), FieldValue.OfText(" Key account "));
    }

    // Fixing the capitalization is a change, so the history records it
    [Fact]
    public void Equality_TextIsCaseSensitive() =>
        Assert.NotEqual(FieldValue.OfText("key account"), FieldValue.OfText("Key account"));
}
