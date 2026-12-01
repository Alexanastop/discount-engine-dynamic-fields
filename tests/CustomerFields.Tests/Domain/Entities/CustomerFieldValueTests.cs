namespace CustomerFields.Tests.Domain.Entities;

public class CustomerFieldValueTests
{
    [Fact]
    public void Create_StartsEmpty_WithNoHistory()
    {
        var customerId = Guid.NewGuid();
        var notes = Notes();

        var value = CustomerFieldValue.Create(customerId, notes.Id);

        Assert.Equal(customerId, value.CustomerId);
        Assert.Equal(notes.Id, value.FieldId);
        Assert.Equal(FieldValue.Empty, value.Value);
        Assert.Empty(value.History);
    }

    [Fact]
    public void Create_EmptyCustomerId_Throws() =>
        Assert.Throws<ArgumentException>(() => CustomerFieldValue.Create(Guid.Empty, Notes().Id));

    [Fact]
    public void Create_EmptyFieldId_Throws() =>
        Assert.Throws<ArgumentException>(() => CustomerFieldValue.Create(Guid.NewGuid(), Guid.Empty));

    [Fact]
    public void Change_FirstValue_RecordsATransitionFromNothing()
    {
        var notes = Notes();
        var value = EmptyValueOf(notes);

        Assert.True(value.Change(notes, FieldValue.OfText("Key account"), Monday));

        Assert.Equal(FieldValue.OfText("Key account"), value.Value);
        var change = Assert.Single(value.History);
        Assert.Null(change.OldValue);
        Assert.Equal("Key account", change.NewValue);
        Assert.Equal(Monday, change.ChangedAt);
    }

    [Fact]
    public void Change_ConsecutiveValues_RecordsEachTransitionWithItsTime()
    {
        var notes = Notes();
        var value = EmptyValueOf(notes);

        value.Change(notes, FieldValue.OfText("Key account"), Monday);
        value.Change(notes, FieldValue.OfText("Former key account"), Tuesday);

        Assert.Collection(value.History,
            c => { Assert.Null(c.OldValue); Assert.Equal("Key account", c.NewValue); Assert.Equal(Monday, c.ChangedAt); },
            c => { Assert.Equal("Key account", c.OldValue); Assert.Equal("Former key account", c.NewValue); Assert.Equal(Tuesday, c.ChangedAt); });
    }

    [Fact]
    public void Change_DropdownOption_RecordsTheLabels()
    {
        var segment = Segment();
        var value = EmptyValueOf(segment);

        value.Change(segment, segment.Pick("Retail"), Monday);
        value.Change(segment, segment.Pick("Wholesale"), Tuesday);

        Assert.Equal(segment.Pick("Wholesale"), value.Value);
        Assert.Equal("Retail", value.History[^1].OldValue);
        Assert.Equal("Wholesale", value.History[^1].NewValue);
    }

    [Fact]
    public void Change_SameValue_ReturnsFalse_AndRecordsNothing()
    {
        var notes = Notes();
        var value = EmptyValueOf(notes);
        value.Change(notes, FieldValue.OfText("Key account"), Monday);

        Assert.False(value.Change(notes, FieldValue.OfText(" Key account "), Tuesday));
        Assert.Single(value.History);
    }

    [Fact]
    public void Change_Clearing_RecordsATransitionToNothing()
    {
        var segment = Segment();
        var value = EmptyValueOf(segment);
        value.Change(segment, segment.Pick("Retail"), Monday);

        Assert.True(value.Change(segment, FieldValue.Empty, Tuesday));

        Assert.Equal(FieldValue.Empty, value.Value);
        Assert.Equal("Retail", value.History[^1].OldValue);
        Assert.Null(value.History[^1].NewValue);
    }

    [Fact]
    public void Change_ClearingAnEmptyValue_RecordsNothing()
    {
        var notes = Notes();

        Assert.False(EmptyValueOf(notes).Change(notes, FieldValue.Empty, Monday));
    }

    [Fact]
    public void Change_TextOnADropdown_Throws()
    {
        var segment = Segment();

        Assert.Throws<InvalidFieldValueException>(() => EmptyValueOf(segment).Change(segment, FieldValue.OfText("Retail"), Monday));
    }

    [Fact]
    public void Change_OptionOnATextbox_Throws()
    {
        var notes = Notes();

        Assert.Throws<InvalidFieldValueException>(() => EmptyValueOf(notes).Change(notes, FieldValue.OfOption(Guid.NewGuid()), Monday));
    }

    [Fact]
    public void Change_OptionOfAnotherField_Throws()
    {
        var segment = Segment();
        var otherOption = Segment().Pick("Retail");

        Assert.Throws<InvalidFieldValueException>(() => EmptyValueOf(segment).Change(segment, otherOption, Monday));
    }

    [Fact]
    public void Change_ToADeactivatedOption_Throws()
    {
        var segment = Segment();
        segment.DeactivateOption(segment.OptionId("Retail"));

        Assert.Throws<InvalidFieldValueException>(() => EmptyValueOf(segment).Change(segment, segment.Pick("Retail"), Monday));
    }

    [Fact]
    public void Change_FromADeactivatedOption_RecordsItsLabel()
    {
        var segment = Segment();
        var value = EmptyValueOf(segment);
        value.Change(segment, segment.Pick("Retail"), Monday);
        segment.DeactivateOption(segment.OptionId("Retail"));

        value.Change(segment, segment.Pick("Wholesale"), Tuesday);

        Assert.Equal("Retail", value.History[^1].OldValue);
    }

    [Fact]
    public void Change_SameDeactivatedOption_ReturnsFalse()
    {
        var segment = Segment();
        var value = EmptyValueOf(segment);
        value.Change(segment, segment.Pick("Retail"), Monday);
        segment.DeactivateOption(segment.OptionId("Retail"));

        Assert.False(value.Change(segment, segment.Pick("Retail"), Tuesday));
    }

    [Fact]
    public void Change_OnADeactivatedField_Throws()
    {
        var notes = Notes();
        var value = EmptyValueOf(notes);
        value.Change(notes, FieldValue.OfText("Key account"), Monday);
        notes.Deactivate();

        Assert.Throws<InvalidFieldValueException>(() => value.Change(notes, FieldValue.Empty, Tuesday));
    }

    // A form that sends back every value of the profile must not fail on fields nobody touched
    [Fact]
    public void Change_SameValueOnADeactivatedField_ReturnsFalse()
    {
        var notes = Notes();
        var value = EmptyValueOf(notes);
        value.Change(notes, FieldValue.OfText("Key account"), Monday);
        notes.Deactivate();

        Assert.False(value.Change(notes, FieldValue.OfText("Key account"), Tuesday));
    }

    [Fact]
    public void Change_Rejected_LeavesTheValueAndTheHistoryAsTheyWere()
    {
        var segment = Segment();
        var value = EmptyValueOf(segment);
        value.Change(segment, segment.Pick("Retail"), Monday);

        Assert.Throws<InvalidFieldValueException>(() => value.Change(segment, FieldValue.OfText("Wholesale"), Tuesday));

        Assert.Equal(segment.Pick("Retail"), value.Value);
        Assert.Single(value.History);
    }

    [Fact]
    public void Change_WithAnotherFieldsDefinition_Throws()
    {
        var value = EmptyValueOf(Notes());

        Assert.Throws<ArgumentException>(() => value.Change(Notes(), FieldValue.OfText("Key account"), Monday));
    }

    [Fact]
    public void Change_StoresTheTimeInUtc()
    {
        var notes = Notes();
        var value = EmptyValueOf(notes);
        var athens = new DateTimeOffset(2026, 11, 30, 11, 0, 0, TimeSpan.FromHours(2));

        value.Change(notes, FieldValue.OfText("Key account"), athens);

        var changedAt = Assert.Single(value.History).ChangedAt;
        Assert.Equal(TimeSpan.Zero, changedAt.Offset);
        Assert.Equal(athens, changedAt);   // the same instant
    }
}
