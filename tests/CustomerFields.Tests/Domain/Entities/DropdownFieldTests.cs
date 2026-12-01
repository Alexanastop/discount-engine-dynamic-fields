namespace CustomerFields.Tests.Domain.Entities;

public class DropdownFieldTests
{
    [Fact]
    public void Create_KeepsTheOptionsInTheGivenOrder()
    {
        var options = Segment().Options.OrderBy(option => option.SortOrder).ToList();

        Assert.Equal(["Retail", "Wholesale", "Public sector"], options.Select(option => option.Label));
        Assert.Equal([0, 1, 2], options.Select(option => option.SortOrder));
        Assert.All(options, option => Assert.True(option.IsActive));
        Assert.Equal(3, options.Select(option => option.Id).Distinct().Count());
    }

    [Fact]
    public void Create_TrimsTheNameAndTheLabels()
    {
        var field = DropdownField.Create("  Segment ", [" Retail  "]);

        Assert.Equal("Segment", field.Name);
        Assert.Equal("Retail", Assert.Single(field.Options).Label);
    }

    [Fact]
    public void Create_WithoutOptions_Throws() =>
        Assert.Throws<InvalidFieldDefinitionException>(() => DropdownField.Create("Segment", []));

    [Fact]
    public void Create_MaxOptions_IsAccepted() =>
        Assert.Equal(DropdownField.MaxOptions, DropdownField.Create("Segment", Labels(DropdownField.MaxOptions)).Options.Count);

    [Fact]
    public void Create_TooManyOptions_Throws() =>
        Assert.Throws<InvalidFieldDefinitionException>(() => DropdownField.Create("Segment", Labels(DropdownField.MaxOptions + 1)));

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_BlankLabel_Throws(string label) =>
        Assert.Throws<InvalidFieldDefinitionException>(() => DropdownField.Create("Segment", ["Retail", label]));

    [Fact]
    public void Create_LabelOfMaxLength_IsAccepted() =>
        Assert.Equal(
            FieldOption.MaxLabelLength,
            Assert.Single(DropdownField.Create("Segment", [new string('x', FieldOption.MaxLabelLength)]).Options).Label.Length);

    [Fact]
    public void Create_LabelTooLong_Throws() =>
        Assert.Throws<InvalidFieldDefinitionException>(() =>
            DropdownField.Create("Segment", [new string('x', FieldOption.MaxLabelLength + 1)]));

    [Theory]
    [InlineData("Retail", "retail")]
    [InlineData("Retail", " Retail ")]
    [InlineData("Λιανική", "λιανική")]
    public void Create_SameLabelTwice_IgnoringCaseAndSpaces_Throws(string first, string second) =>
        Assert.Throws<InvalidFieldDefinitionException>(() => DropdownField.Create("Segment", [first, second]));

    [Fact]
    public void DeactivateOption_DeactivatesOnlyThatOption()
    {
        var segment = Segment();

        segment.DeactivateOption(segment.OptionId("Retail"));

        Assert.Equal(
            ["Wholesale", "Public sector"],
            segment.Options.Where(option => option.IsActive).OrderBy(option => option.SortOrder).Select(option => option.Label));
        Assert.True(segment.IsActive);
    }

    [Fact]
    public void DeactivateOption_Again_DoesNothing()
    {
        var segment = Segment();
        var retail = segment.OptionId("Retail");

        segment.DeactivateOption(retail);
        segment.DeactivateOption(retail);

        Assert.False(segment.FindOption(retail)?.IsActive);
    }

    [Fact]
    public void DeactivateOption_LastActiveOption_Throws()
    {
        var segment = Segment();
        segment.DeactivateOption(segment.OptionId("Retail"));
        segment.DeactivateOption(segment.OptionId("Wholesale"));

        Assert.Throws<InvalidFieldDefinitionException>(() => segment.DeactivateOption(segment.OptionId("Public sector")));
        Assert.True(segment.FindOption(segment.OptionId("Public sector"))?.IsActive);
    }

    [Fact]
    public void DeactivateOption_UnknownOption_Throws() =>
        Assert.Throws<ArgumentException>(() => Segment().DeactivateOption(Guid.NewGuid()));

    private static IEnumerable<string> Labels(int count) =>
        Enumerable.Range(1, count).Select(i => $"Option {i}");
}
