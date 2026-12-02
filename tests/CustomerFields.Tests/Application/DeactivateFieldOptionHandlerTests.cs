namespace CustomerFields.Tests.Application;

public class DeactivateFieldOptionHandlerTests
{
    private readonly InMemoryCustomerFields _store = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private DeactivateFieldOptionHandler Handler => new(_store, _store);

    [Fact]
    public async Task HandleAsync_UnknownField_ReturnsFalse() =>
        Assert.False(await Handler.HandleAsync(new DeactivateFieldOptionCommand(Guid.NewGuid(), Guid.NewGuid()), Ct));

    // A textbox has no options, so for a request the option simply doesn't exist (404), rather than a 500
    [Fact]
    public async Task HandleAsync_Textbox_ReturnsFalse()
    {
        var notes = _store.Seed(Notes());

        Assert.False(await Handler.HandleAsync(new DeactivateFieldOptionCommand(notes.Id, Guid.NewGuid()), Ct));
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_UnknownOption_ReturnsFalse()
    {
        var segment = _store.Seed(Segment());

        Assert.False(await Handler.HandleAsync(new DeactivateFieldOptionCommand(segment.Id, Guid.NewGuid()), Ct));
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_DeactivatesTheOption_AndSaves()
    {
        var segment = _store.Seed(Segment());
        var retail = segment.OptionId("Retail");

        Assert.True(await Handler.HandleAsync(new DeactivateFieldOptionCommand(segment.Id, retail), Ct));

        Assert.False(segment.FindOption(retail)?.IsActive);
        Assert.Equal(1, _store.SaveCount);
    }

    // Deactivating again is not "not found": the API answers the same both times
    [Fact]
    public async Task HandleAsync_AlreadyInactiveOption_ReturnsTrue()
    {
        var segment = _store.Seed(Segment());
        var retail = segment.OptionId("Retail");
        segment.DeactivateOption(retail);

        Assert.True(await Handler.HandleAsync(new DeactivateFieldOptionCommand(segment.Id, retail), Ct));

        Assert.False(segment.FindOption(retail)?.IsActive);
    }

    [Fact]
    public async Task HandleAsync_LastActiveOption_Throws_AndSavesNothing()
    {
        var segment = _store.Seed(DropdownField.Create("Segment", ["Retail"]));

        await Assert.ThrowsAsync<InvalidFieldDefinitionException>(() =>
            Handler.HandleAsync(new DeactivateFieldOptionCommand(segment.Id, segment.OptionId("Retail")), Ct));

        Assert.Equal(0, _store.SaveCount);
    }
}
