using CustomerFields.Application.Exceptions;
using CustomerFields.Application.Queries;
using CustomerFields.Domain.Entities;
using CustomerFields.Domain.Exceptions;
using CustomerFields.Domain.ValueObjects;
using Infrastructure.CustomerFields.Persistence;
using Microsoft.Data.SqlClient;

namespace Infrastructure.IntegrationTests.CustomerFields;

/// <summary>
/// The mapping and the database's guarantees: the tenant on every row, the query filters, the keys and
/// constraints, and the conflicts that become a 409. Each test works in its own new tenant.
/// </summary>
[Collection(DatabaseDefinition.Name)]
public class CustomerFieldsPersistenceTests(DatabaseFixture database)
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Dropdown_LoadsAsADropdown_WithAllItsOptions()
    {
        var tenantId = Guid.NewGuid();
        var created = await CreateAsync(tenantId, "Segment", FieldType.Dropdown, "Retail", "Wholesale", "Public sector");

        await using var request = new CustomerFieldsRequest(database, tenantId);
        var field = await request.Fields.FindAsync(created.Id, Ct);

        var dropdown = Assert.IsType<DropdownField>(field);
        Assert.Equal(["Retail", "Wholesale", "Public sector"], dropdown.Options.OrderBy(o => o.SortOrder).Select(o => o.Label));
    }

    [Fact]
    public async Task Textbox_LoadsAsATextbox()
    {
        var tenantId = Guid.NewGuid();
        var created = await CreateAsync(tenantId, "Notes", FieldType.Textbox);

        await using var request = new CustomerFieldsRequest(database, tenantId);

        Assert.IsType<TextboxField>(await request.Fields.FindAsync(created.Id, Ct));
    }

    [Fact]
    public async Task EveryNewRow_GetsTheCurrentTenant()
    {
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var segment = await CreateAsync(tenantId, "Segment", FieldType.Dropdown, "Retail", "Wholesale");

        // The first value is added with its history; the second change adds history to a loaded value
        await using (var request = new CustomerFieldsRequest(database, tenantId))
        {
            await request.SetAsync(customerId, segment.Id, optionId: segment.Options[0].Id);
        }

        await using (var request = new CustomerFieldsRequest(database, tenantId))
        {
            await request.SetAsync(customerId, segment.Id, optionId: segment.Options[1].Id);
        }

        await using var db = database.CreateCustomerFieldsContext(tenantId);
        var fieldId = segment.Id;
        Assert.Equal([tenantId], await TenantsOf(db.CustomerFields.Where(f => f.Id == fieldId)));
        Assert.Equal([tenantId], await TenantsOf(db.FieldOptions.Where(o => EF.Property<Guid>(o, "FieldId") == fieldId)));
        Assert.Equal([tenantId], await TenantsOf(db.CustomerFieldValues.Where(v => v.FieldId == fieldId)));
        Assert.Equal([tenantId], await TenantsOf(db.CustomerFieldValueChanges.Where(c => EF.Property<Guid>(c, "FieldId") == fieldId)));
        Assert.Equal(2, await db.CustomerFieldValueChanges.CountAsync(c => EF.Property<Guid>(c, "FieldId") == fieldId, Ct));
    }

    [Fact]
    public async Task QueryFilter_HidesAnotherTenantsFields()
    {
        var tenantA = Guid.NewGuid();
        var tenantB = Guid.NewGuid();
        var fieldOfA = await CreateAsync(tenantA, "Segment", FieldType.Textbox);

        await using var request = new CustomerFieldsRequest(database, tenantB);

        Assert.Null(await request.Fields.FindAsync(fieldOfA.Id, Ct));
        Assert.Null(await request.Queries.GetFieldAsync(fieldOfA.Id, Ct));
        Assert.False(await request.Fields.NameExistsAsync("Segment", Ct));
        Assert.Empty(await request.Queries.ListFieldsAsync(Ct));
        Assert.Null(await request.Queries.GetHistoryAsync(Guid.NewGuid(), fieldOfA.Id, Ct));
    }

    [Fact]
    public async Task SameName_InAnotherTenant_IsAllowed()
    {
        await CreateAsync(Guid.NewGuid(), "Segment", FieldType.Textbox);

        var created = await CreateAsync(Guid.NewGuid(), "Segment", FieldType.Textbox);

        Assert.Equal("Segment", created.Name);
    }

    [Fact]
    public async Task UniqueIndex_SameNameAtTheSameTime_SecondGetsConflict()
    {
        var tenantId = Guid.NewGuid();
        await using var first = new CustomerFieldsRequest(database, tenantId);
        await using var second = new CustomerFieldsRequest(database, tenantId);

        // Both passed the handler's check before either saved; the index ignores case, as the domain does
        first.Fields.Add(TextboxField.Create("Notes"));
        second.Fields.Add(TextboxField.Create("notes"));
        await first.UnitOfWork.SaveChangesAsync(Ct);

        var conflict = await Assert.ThrowsAsync<ConflictException>(() => second.UnitOfWork.SaveChangesAsync(Ct));
        Assert.Contains("same name", conflict.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PrimaryKey_FirstValueAtTheSameTime_SecondGetsConflict()
    {
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var notes = await CreateAsync(tenantId, "Notes", FieldType.Textbox);
        await using var first = new CustomerFieldsRequest(database, tenantId);
        await using var second = new CustomerFieldsRequest(database, tenantId);

        // Both found no value and created one, before either saved
        await AddFirstValueAsync(first, customerId, notes.Id, "Key account");
        await AddFirstValueAsync(second, customerId, notes.Id, "Strategic");
        await first.UnitOfWork.SaveChangesAsync(Ct);

        var conflict = await Assert.ThrowsAsync<ConflictException>(() => second.UnitOfWork.SaveChangesAsync(Ct));
        Assert.Contains("set this value", conflict.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RowVersion_TwoOptionsDeactivatedAtTheSameTime_SecondGetsConflict_AndOneOptionStaysActive()
    {
        var tenantId = Guid.NewGuid();
        var segment = await CreateAsync(tenantId, "Segment", FieldType.Dropdown, "Retail", "Wholesale");
        await using var first = new CustomerFieldsRequest(database, tenantId);
        await using var second = new CustomerFieldsRequest(database, tenantId);

        // Each loaded two active options, so each passed the "last active option" rule, for a different row
        var firstCopy = (DropdownField)(await first.Fields.FindAsync(segment.Id, Ct))!;
        var secondCopy = (DropdownField)(await second.Fields.FindAsync(segment.Id, Ct))!;
        firstCopy.DeactivateOption(segment.Options[0].Id);
        secondCopy.DeactivateOption(segment.Options[1].Id);
        await first.UnitOfWork.SaveChangesAsync(Ct);

        var conflict = await Assert.ThrowsAsync<ConflictException>(() => second.UnitOfWork.SaveChangesAsync(Ct));
        Assert.Contains("changed this field", conflict.Message, StringComparison.Ordinal);

        await using var check = new CustomerFieldsRequest(database, tenantId);
        var field = await check.Queries.GetFieldAsync(segment.Id, Ct);
        Assert.Equal([false, true], field!.Options.Select(option => option.IsActive));
    }

    [Fact]
    public async Task RowVersion_ChangingAnOption_MovesTheFieldsRowVersion()
    {
        var tenantId = Guid.NewGuid();
        var segment = await CreateAsync(tenantId, "Segment", FieldType.Dropdown, "Retail", "Wholesale");
        var before = await RowVersionOfAsync(tenantId, segment.Id);

        await using (var request = new CustomerFieldsRequest(database, tenantId))
        {
            Assert.True(await request.DeactivateOptionAsync(segment.Id, segment.Options[0].Id));
        }

        Assert.NotEqual(before, await RowVersionOfAsync(tenantId, segment.Id));
    }

    // One after the other, deactivating again changes nothing (204 both times). At the same moment, both change
    // the field's row, so the second is a conflict like any other (409), and its retry succeeds.
    [Fact]
    public async Task RowVersion_FieldDeactivatedTwiceAtTheSameTime_SecondGetsConflict_AndItsRetrySucceeds()
    {
        var tenantId = Guid.NewGuid();
        var notes = await CreateAsync(tenantId, "Notes", FieldType.Textbox);
        await using var first = new CustomerFieldsRequest(database, tenantId);
        await using var second = new CustomerFieldsRequest(database, tenantId);

        // Both loaded the field while it was still active
        (await first.Fields.FindAsync(notes.Id, Ct))!.Deactivate();
        (await second.Fields.FindAsync(notes.Id, Ct))!.Deactivate();
        await first.UnitOfWork.SaveChangesAsync(Ct);

        var conflict = await Assert.ThrowsAsync<ConflictException>(() => second.UnitOfWork.SaveChangesAsync(Ct));
        Assert.Contains("changed this field", conflict.Message, StringComparison.Ordinal);

        // The retry is a new request: it loads the field inactive, so nothing changes and nothing conflicts
        await using var retry = new CustomerFieldsRequest(database, tenantId);
        Assert.True(await retry.DeactivateFieldAsync(notes.Id));
    }

    [Fact]
    public async Task RowVersion_ChangeAtTheSameTime_SecondGetsConflict_AndTheHistorySkipsNothing()
    {
        var tenantId = Guid.NewGuid();
        var customerId = Guid.NewGuid();
        var notes = await CreateAsync(tenantId, "Notes", FieldType.Textbox);
        await using (var request = new CustomerFieldsRequest(database, tenantId))
        {
            await request.SetAsync(customerId, notes.Id, "Key account");
        }

        await using var first = new CustomerFieldsRequest(database, tenantId);
        await using var second = new CustomerFieldsRequest(database, tenantId);

        // Both loaded "Key account" and changed it, before either saved
        await ChangeLoadedValueAsync(first, customerId, notes.Id, "Strategic");
        await ChangeLoadedValueAsync(second, customerId, notes.Id, "Dormant");
        await first.UnitOfWork.SaveChangesAsync(Ct);

        await Assert.ThrowsAsync<ConflictException>(() => second.UnitOfWork.SaveChangesAsync(Ct));

        await using var check = new CustomerFieldsRequest(database, tenantId);
        var history = await check.Queries.GetHistoryAsync(customerId, notes.Id, Ct);
        Assert.Equal(["Key account", "Strategic"], history!.Select(change => change.NewValue));
    }

    [Fact]
    public async Task CheckConstraint_RejectsATextAndAnOptionTogether()
    {
        var tenantId = Guid.NewGuid();
        var segment = await CreateAsync(tenantId, "Segment", FieldType.Dropdown, "Retail");
        await using var db = database.CreateCustomerFieldsContext(tenantId);

        // A row written outside the domain, which could never build such a value; the option is real,
        // so only the check constraint is broken
        var error = await Assert.ThrowsAsync<SqlException>(() => InsertValueAsync(
            db, tenantId, segment.Id, text: "Key account", optionId: segment.Options[0].Id));

        Assert.Contains("CK_CustomerFieldValues_TextOrOption", error.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task ForeignKey_RejectsAnOptionThatIsNotOneOfTheFields(bool optionOfAnotherField)
    {
        var tenantId = Guid.NewGuid();
        var segment = await CreateAsync(tenantId, "Segment", FieldType.Dropdown, "Retail");
        var priority = await CreateAsync(tenantId, "Priority", FieldType.Dropdown, "High");
        await using var db = database.CreateCustomerFieldsContext(tenantId);

        // Without this key, the value would load, and its next change would fail: no label to record
        var optionId = optionOfAnotherField ? priority.Options[0].Id : Guid.NewGuid();
        var error = await Assert.ThrowsAsync<SqlException>(() => InsertValueAsync(db, tenantId, segment.Id, text: null, optionId));

        Assert.Contains("FK_CustomerFieldValues_FieldOptions_TenantId_FieldId_OptionId", error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task UniqueIndex_LabelsTheDatabaseTreatsAsTheSame_AreAnInvalidDefinition()
    {
        await using var request = new CustomerFieldsRequest(database, Guid.NewGuid());

        // Different to the domain, which ignores case only; the same to the column's collation
        await Assert.ThrowsAsync<InvalidFieldDefinitionException>(() =>
            request.CreateAsync("Street type", FieldType.Dropdown, "Straße", "Strasse"));
    }

    [Fact]
    public async Task ForeignKey_RejectsAValueForAnotherTenantsField()
    {
        var tenantA = Guid.NewGuid();
        var fieldOfB = await CreateAsync(Guid.NewGuid(), "Notes", FieldType.Textbox);
        await using var db = database.CreateCustomerFieldsContext(tenantA);

        // Code that skipped the repository's lookup, which would not have found the field
        db.CustomerFieldValues.Add(CustomerFieldValue.Create(Guid.NewGuid(), fieldOfB.Id));

        await Assert.ThrowsAsync<DbUpdateException>(() => db.SaveChangesAsync(Ct));
    }

    private async Task<CustomerFieldDto> CreateAsync(Guid tenantId, string name, FieldType type, params string[] optionLabels)
    {
        await using var request = new CustomerFieldsRequest(database, tenantId);
        return await request.CreateAsync(name, type, optionLabels);
    }

    private static async Task AddFirstValueAsync(CustomerFieldsRequest request, Guid customerId, Guid fieldId, string text)
    {
        var field = await request.Fields.FindAsync(fieldId, Ct);
        Assert.Null(await request.Values.FindAsync(customerId, fieldId, Ct));

        var value = CustomerFieldValue.Create(customerId, fieldId);
        value.Change(field!, field!.ValueFrom(text, null), TestValues.Now);
        request.Values.Add(value);
    }

    private static async Task ChangeLoadedValueAsync(CustomerFieldsRequest request, Guid customerId, Guid fieldId, string text)
    {
        var field = await request.Fields.FindAsync(fieldId, Ct);
        var value = await request.Values.FindAsync(customerId, fieldId, Ct);

        value!.Change(field!, field!.ValueFrom(text, null), TestValues.Now);
    }

    private static Task<int> InsertValueAsync(CustomerFieldsDbContext db, Guid tenantId, Guid fieldId, string? text, Guid? optionId) =>
        db.Database.ExecuteSqlAsync(
            $"INSERT INTO customerfields.CustomerFieldValues (TenantId, CustomerId, FieldId, Text, OptionId) VALUES ({tenantId}, {Guid.NewGuid()}, {fieldId}, {text}, {optionId})",
            Ct);

    private async Task<byte[]> RowVersionOfAsync(Guid tenantId, Guid fieldId)
    {
        await using var db = database.CreateCustomerFieldsContext(tenantId);
        return await db.CustomerFields
            .Where(field => field.Id == fieldId)
            .Select(field => EF.Property<byte[]>(field, CustomerFieldsDbContext.RowVersion))
            .SingleAsync(Ct);
    }

    private static Task<List<Guid>> TenantsOf<T>(IQueryable<T> rows)
        where T : class =>
        rows.IgnoreQueryFilters().Select(row => EF.Property<Guid>(row, CustomerFieldsDbContext.TenantId)).Distinct().ToListAsync(Ct);
}
