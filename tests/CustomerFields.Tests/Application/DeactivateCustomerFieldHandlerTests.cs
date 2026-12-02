namespace CustomerFields.Tests.Application;

public class DeactivateCustomerFieldHandlerTests
{
    private readonly InMemoryCustomerFields _store = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private DeactivateCustomerFieldHandler Handler => new(_store, _store);

    [Fact]
    public async Task HandleAsync_UnknownField_ReturnsFalse()
    {
        Assert.False(await Handler.HandleAsync(new DeactivateCustomerFieldCommand(Guid.NewGuid()), Ct));
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_DeactivatesTheField_AndSaves()
    {
        var notes = _store.Seed(Notes());

        Assert.True(await Handler.HandleAsync(new DeactivateCustomerFieldCommand(notes.Id), Ct));

        Assert.False(notes.IsActive);
        Assert.Equal(1, _store.SaveCount);
    }

    // Deactivating again is not "not found": the API answers the same both times
    [Fact]
    public async Task HandleAsync_AlreadyInactive_ReturnsTrue()
    {
        var notes = _store.Seed(Notes());
        notes.Deactivate();

        Assert.True(await Handler.HandleAsync(new DeactivateCustomerFieldCommand(notes.Id), Ct));

        Assert.False(notes.IsActive);
    }
}
