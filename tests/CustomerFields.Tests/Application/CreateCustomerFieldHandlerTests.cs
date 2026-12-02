namespace CustomerFields.Tests.Application;

public class CreateCustomerFieldHandlerTests
{
    private readonly InMemoryCustomerFields _store = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private CreateCustomerFieldHandler Handler => new(_store, _store);

    [Fact]
    public async Task HandleAsync_NewDropdown_SavesIt_AndReturnsIt()
    {
        var result = await Handler.HandleAsync(new CreateCustomerFieldCommand("Segment", FieldType.Dropdown, ["Retail", "Wholesale"]), Ct);

        var saved = Assert.Single(_store.Fields);
        Assert.Equal(saved.Id, result.Id);
        Assert.Equal("Segment", result.Name);
        Assert.Equal(FieldType.Dropdown, result.Type);
        Assert.True(result.IsActive);
        Assert.Equal(["Retail", "Wholesale"], result.Options.Select(option => option.Label));
        Assert.Equal(1, _store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_NewTextbox_HasNoOptions()
    {
        var result = await Handler.HandleAsync(new CreateCustomerFieldCommand("Notes", FieldType.Textbox, []), Ct);

        Assert.Equal(FieldType.Textbox, result.Type);
        Assert.Empty(result.Options);
    }

    [Theory]
    [InlineData("Segment")]
    [InlineData(" segment ")]
    public async Task HandleAsync_NameTaken_IgnoringCaseAndSpaces_ThrowsConflict_AndSavesNothing(string name)
    {
        _store.Seed(Segment());

        await Assert.ThrowsAsync<ConflictException>(() =>
            Handler.HandleAsync(new CreateCustomerFieldCommand(name, FieldType.Textbox, []), Ct));

        Assert.Single(_store.Fields);
        Assert.Equal(0, _store.SaveCount);
    }

    [Fact]
    public async Task HandleAsync_InvalidDefinition_Throws_AndSavesNothing()
    {
        await Assert.ThrowsAsync<InvalidFieldDefinitionException>(() =>
            Handler.HandleAsync(new CreateCustomerFieldCommand("Segment", FieldType.Dropdown, []), Ct));

        Assert.Empty(_store.Fields);
        Assert.Equal(0, _store.SaveCount);
    }
}
