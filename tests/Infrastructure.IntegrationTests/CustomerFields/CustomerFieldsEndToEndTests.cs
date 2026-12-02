using CustomerFields.Application.Queries;
using CustomerFields.Domain.Exceptions;
using CustomerFields.Domain.ValueObjects;

namespace Infrastructure.IntegrationTests.CustomerFields;

/// <summary>
/// The real handlers, repositories and queries against SQL Server, one request per step: fields are
/// created, values set and changed, and the read side shows the profile and the history.
/// </summary>
[Collection(DatabaseDefinition.Name)]
public class CustomerFieldsEndToEndTests(DatabaseFixture database)
{
    private static readonly DateTimeOffset Later = TestValues.Now.AddHours(1);

    private readonly Guid _tenantId = Guid.NewGuid();
    private readonly Guid _customerId = Guid.NewGuid();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SetThenChange_TheHistoryHasBothTransitions_WithTheirExactTimes()
    {
        var notes = await CreateAsync("Notes", FieldType.Textbox);

        await SetAsync(notes.Id, "Key account", now: TestValues.Now);
        await SetAsync(notes.Id, "Strategic", now: Later);

        Assert.Equal(
            [new ValueChangeDto(null, "Key account", TestValues.Now), new ValueChangeDto("Key account", "Strategic", Later)],
            await HistoryAsync(notes.Id));
        Assert.Equal("Strategic", (await ProfileFieldAsync(notes.Id)).Text);
    }

    [Fact]
    public async Task ALaterChangeWithAnEarlierClock_StaysAfter_SoTheTransitionsChain()
    {
        var notes = await CreateAsync("Notes", FieldType.Textbox);

        await SetAsync(notes.Id, "First", now: TestValues.Now);
        await SetAsync(notes.Id, "Second", now: TestValues.Now.AddMinutes(-1)); // another server, its clock a minute behind

        // In the order saved, not by ChangedAt: each transition starts where the previous one ended
        Assert.Equal(
            [(null, "First"), ("First", "Second")],
            (await HistoryAsync(notes.Id)).Select(change => (change.OldValue, change.NewValue)));
    }

    [Fact]
    public async Task SettingADeactivatedOption_IsRejected()
    {
        var segment = await CreateAsync("Segment", FieldType.Dropdown, "Retail", "Wholesale");
        var retail = segment.Options[0].Id;
        await using (var request = new CustomerFieldsRequest(database, _tenantId))
        {
            Assert.True(await request.DeactivateOptionAsync(segment.Id, retail));
        }

        // The option loads with the dropdown as inactive, so the domain refuses it
        await using var next = new CustomerFieldsRequest(database, _tenantId);
        await Assert.ThrowsAsync<InvalidFieldValueException>(() => next.SetAsync(_customerId, segment.Id, optionId: retail));
    }

    [Fact]
    public async Task ClearingAValue_RecordsTheTransitionToNone_AndTheProfileShowsNone()
    {
        var notes = await CreateAsync("Notes", FieldType.Textbox);
        await SetAsync(notes.Id, "Key account");

        await SetAsync(notes.Id, text: null);

        Assert.Equal(new ValueChangeDto("Key account", null, TestValues.Now), (await HistoryAsync(notes.Id))[^1]);
        Assert.Null((await ProfileFieldAsync(notes.Id)).Text);
    }

    [Fact]
    public async Task DeactivatedOption_StaysOnTheProfile_ButIsNoLongerOffered()
    {
        var segment = await CreateAsync("Segment", FieldType.Dropdown, "Retail", "Wholesale", "Public sector");
        var retail = segment.Options[0].Id;
        await SetAsync(segment.Id, optionId: retail);

        await using (var request = new CustomerFieldsRequest(database, _tenantId))
        {
            Assert.True(await request.DeactivateOptionAsync(segment.Id, retail));
        }

        var onProfile = await ProfileFieldAsync(segment.Id);
        Assert.Equal(retail, onProfile.OptionId);
        Assert.Equal("Retail", onProfile.OptionLabel);
        Assert.Equal(["Wholesale", "Public sector"], onProfile.Options.Select(option => option.Label));
        Assert.Equal(new ValueChangeDto(null, "Retail", TestValues.Now), Assert.Single(await HistoryAsync(segment.Id)));
    }

    [Fact]
    public async Task Profile_ShowsTheActiveFieldsByName_WithThisCustomersValuesOnly()
    {
        var segment = await CreateAsync("Segment", FieldType.Dropdown, "Retail", "Wholesale");
        var notes = await CreateAsync("Notes", FieldType.Textbox);
        var archived = await CreateAsync("Archived", FieldType.Textbox);
        await SetAsync(notes.Id, "Key account");
        await using (var request = new CustomerFieldsRequest(database, _tenantId))
        {
            Assert.True(await request.DeactivateFieldAsync(archived.Id));
        }

        await using var read = new CustomerFieldsRequest(database, _tenantId);
        var profile = await read.Queries.GetProfileAsync(_customerId, Ct);
        var newCustomersProfile = await read.Queries.GetProfileAsync(Guid.NewGuid(), Ct);

        Assert.Equal(["Notes", "Segment"], profile.Select(field => field.Name));
        Assert.Equal(["Key account", null], profile.Select(field => field.Text));
        Assert.Equal([null, null], newCustomersProfile.Select(field => field.Text));
        Assert.Equal(["Retail", "Wholesale"], profile.Single(field => field.FieldId == segment.Id).Options.Select(option => option.Label));
    }

    [Fact]
    public async Task ListFields_SortsByName_WithOptionsInDisplayOrder_ActiveOrNot()
    {
        await CreateAsync("Zone", FieldType.Textbox);
        // Neither alphabetical nor the order of the random ids: the order they were given in
        var priority = await CreateAsync("Priority", FieldType.Dropdown, "Medium", "High", "Low");
        await using (var request = new CustomerFieldsRequest(database, _tenantId))
        {
            Assert.True(await request.DeactivateOptionAsync(priority.Id, priority.Options[1].Id));
        }

        await using var read = new CustomerFieldsRequest(database, _tenantId);
        var fields = await read.Queries.ListFieldsAsync(Ct);

        Assert.Equal(["Priority", "Zone"], fields.Select(field => field.Name));
        Assert.Equal(["Medium", "High", "Low"], fields[0].Options.Select(option => option.Label));
        Assert.Equal([true, false, true], fields[0].Options.Select(option => option.IsActive));
        Assert.Empty(fields[1].Options);
    }

    [Fact]
    public async Task GetField_ReturnsItWithItsOptionsInDisplayOrder_AndNullForAnUnknownField()
    {
        var priority = await CreateAsync("Priority", FieldType.Dropdown, "Medium", "High", "Low");

        await using var read = new CustomerFieldsRequest(database, _tenantId);
        var field = await read.Queries.GetFieldAsync(priority.Id, Ct);

        Assert.Equal(("Priority", FieldType.Dropdown, true), (field!.Name, field.Type, field.IsActive));
        Assert.Equal(["Medium", "High", "Low"], field.Options.Select(option => option.Label));
        Assert.Null(await read.Queries.GetFieldAsync(Guid.NewGuid(), Ct));
    }

    [Fact]
    public async Task History_IsNullForAnUnknownField_AndEmptyForAValueNeverSet()
    {
        var notes = await CreateAsync("Notes", FieldType.Textbox);

        await using var read = new CustomerFieldsRequest(database, _tenantId);

        Assert.Null(await read.Queries.GetHistoryAsync(_customerId, Guid.NewGuid(), Ct));
        Assert.Empty((await read.Queries.GetHistoryAsync(_customerId, notes.Id, Ct))!);
    }

    private async Task<CustomerFieldDto> CreateAsync(string name, FieldType type, params string[] optionLabels)
    {
        await using var request = new CustomerFieldsRequest(database, _tenantId);
        return await request.CreateAsync(name, type, optionLabels);
    }

    private async Task SetAsync(Guid fieldId, string? text = null, Guid? optionId = null, DateTimeOffset? now = null)
    {
        await using var request = new CustomerFieldsRequest(database, _tenantId, now);
        Assert.NotNull(await request.SetAsync(_customerId, fieldId, text, optionId));
    }

    private async Task<IReadOnlyList<ValueChangeDto>> HistoryAsync(Guid fieldId)
    {
        await using var read = new CustomerFieldsRequest(database, _tenantId);
        return (await read.Queries.GetHistoryAsync(_customerId, fieldId, Ct))!;
    }

    private async Task<ProfileFieldDto> ProfileFieldAsync(Guid fieldId)
    {
        await using var read = new CustomerFieldsRequest(database, _tenantId);
        return (await read.Queries.GetProfileAsync(_customerId, Ct)).Single(field => field.FieldId == fieldId);
    }
}
