namespace CustomerFields.Tests.Application;

public class SetCustomerFieldValueHandlerTests
{
    private readonly InMemoryCustomerFields _store = new();
    private readonly Guid _customerId = Guid.NewGuid();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private SetCustomerFieldValueHandler HandlerAt(DateTimeOffset now) => new(_store, _store, _store, new FixedTimeProvider(now));

    [Fact]
    public async Task HandleAsync_UnknownField_ReturnsNull()
    {
        var result = await HandlerAt(Monday).HandleAsync(new SetCustomerFieldValueCommand(_customerId, Guid.NewGuid(), "Key account", null), Ct);

        Assert.Null(result);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_FirstValue_AddsIt_WithItsTransitionAtTheCurrentTime()
    {
        var notes = _store.Seed(Notes());

        var result = await HandlerAt(Monday).HandleAsync(new SetCustomerFieldValueCommand(_customerId, notes.Id, "Key account", null), Ct);

        Assert.Equal(new ValueChangeDto(null, "Key account", Monday), result?.Change);
        var value = Assert.Single(_store.Values);
        Assert.Equal(_customerId, value.CustomerId);
        Assert.Equal(FieldValue.OfText("Key account"), value.Value);
        Assert.Equal(1, _store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_ExistingValue_RecordsTheTransition()
    {
        var segment = _store.Seed(Segment());
        await HandlerAt(Monday).HandleAsync(new SetCustomerFieldValueCommand(_customerId, segment.Id, null, segment.OptionId("Retail")), Ct);

        var result = await HandlerAt(Tuesday).HandleAsync(new SetCustomerFieldValueCommand(_customerId, segment.Id, null, segment.OptionId("Wholesale")), Ct);

        Assert.Equal(new ValueChangeDto("Retail", "Wholesale", Tuesday), result?.Change);
        Assert.Single(_store.Values);
        Assert.Equal(2, _store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_SameValue_ChangesNothing_AndDoesNotSave()
    {
        var notes = _store.Seed(Notes());
        await HandlerAt(Monday).HandleAsync(new SetCustomerFieldValueCommand(_customerId, notes.Id, "Key account", null), Ct);

        var result = await HandlerAt(Tuesday).HandleAsync(new SetCustomerFieldValueCommand(_customerId, notes.Id, "Key account", null), Ct);

        Assert.False(result?.Changed);
        Assert.Equal(1, _store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_ClearingAnExistingValue_RecordsTheTransitionToNone()
    {
        var notes = _store.Seed(Notes());
        await HandlerAt(Monday).HandleAsync(new SetCustomerFieldValueCommand(_customerId, notes.Id, "Key account", null), Ct);

        var result = await HandlerAt(Tuesday).HandleAsync(new SetCustomerFieldValueCommand(_customerId, notes.Id, null, null), Ct);

        Assert.Equal(new ValueChangeDto("Key account", null, Tuesday), result?.Change);
        Assert.Equal(FieldValue.Empty, Assert.Single(_store.Values).Value);
        Assert.Equal(2, _store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_ClearingAValueNeverSet_AddsNoEmptyRow()
    {
        var notes = _store.Seed(Notes());

        var result = await HandlerAt(Monday).HandleAsync(new SetCustomerFieldValueCommand(_customerId, notes.Id, null, null), Ct);

        Assert.False(result?.Changed);
        Assert.Empty(_store.Values);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_DifferentCustomers_KeepSeparateValues()
    {
        var notes = _store.Seed(Notes());
        var otherCustomerId = Guid.NewGuid();

        await HandlerAt(Monday).HandleAsync(new SetCustomerFieldValueCommand(_customerId, notes.Id, "Key account", null), Ct);
        await HandlerAt(Monday).HandleAsync(new SetCustomerFieldValueCommand(otherCustomerId, notes.Id, "New customer", null), Ct);

        Assert.Equal(2, _store.Values.Count);
        Assert.Equal(FieldValue.OfText("New customer"), _store.Values.Single(v => v.CustomerId == otherCustomerId).Value);
    }

    [Fact]
    public async Task HandleAsync_TextForADropdown_Throws_AndSavesNothing()
    {
        var segment = _store.Seed(Segment());

        await Assert.ThrowsAsync<InvalidFieldValueException>(() =>
            HandlerAt(Monday).HandleAsync(new SetCustomerFieldValueCommand(_customerId, segment.Id, "", null), Ct));

        Assert.Empty(_store.Values);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_DeactivatedField_Throws_AndSavesNothing()
    {
        var notes = _store.Seed(Notes());
        notes.Deactivate();

        await Assert.ThrowsAsync<InvalidFieldValueException>(() =>
            HandlerAt(Monday).HandleAsync(new SetCustomerFieldValueCommand(_customerId, notes.Id, "Key account", null), Ct));

        Assert.Equal(0, _store.SaveCount);
    }
}
