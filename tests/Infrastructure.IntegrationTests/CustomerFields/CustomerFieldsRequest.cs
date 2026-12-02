using CustomerFields.Application.Commands.CreateCustomerField;
using CustomerFields.Application.Commands.DeactivateCustomerField;
using CustomerFields.Application.Commands.DeactivateFieldOption;
using CustomerFields.Application.Commands.SetCustomerFieldValue;
using CustomerFields.Application.Queries;
using CustomerFields.Domain.ValueObjects;
using Infrastructure.CustomerFields.Persistence;
using Infrastructure.CustomerFields.Queries;
using Infrastructure.CustomerFields.Repositories;

namespace Infrastructure.IntegrationTests.CustomerFields;

/// <summary>
/// One request's worth of the customer fields stack over the test database, for one tenant: a DbContext,
/// the real repositories, unit of work and queries, and the handlers on top of them. Tests use a new one
/// for each step, as each step would be a new request, so nothing comes from an earlier change tracker.
/// </summary>
internal sealed class CustomerFieldsRequest : IAsyncDisposable
{
    private readonly FakeTimeProvider _clock;

    public CustomerFieldsRequest(DatabaseFixture database, Guid tenantId, DateTimeOffset? now = null)
    {
        Db = database.CreateCustomerFieldsContext(tenantId);
        Fields = new CustomerFieldRepository(Db);
        Values = new CustomerFieldValueRepository(Db);
        UnitOfWork = new CustomerFieldsUnitOfWork(Db);
        Queries = new CustomerFieldQueries(Db);
        _clock = new FakeTimeProvider(now ?? TestValues.Now);
    }

    public CustomerFieldsDbContext Db { get; }

    public CustomerFieldRepository Fields { get; }

    public CustomerFieldValueRepository Values { get; }

    public CustomerFieldsUnitOfWork UnitOfWork { get; }

    public CustomerFieldQueries Queries { get; }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public Task<CustomerFieldDto> CreateAsync(string name, FieldType type, params string[] optionLabels) =>
        new CreateCustomerFieldHandler(Fields, UnitOfWork).HandleAsync(new CreateCustomerFieldCommand(name, type, optionLabels), Ct);

    public Task<SetCustomerFieldValueResult?> SetAsync(Guid customerId, Guid fieldId, string? text = null, Guid? optionId = null) =>
        new SetCustomerFieldValueHandler(Fields, Values, UnitOfWork, _clock)
            .HandleAsync(new SetCustomerFieldValueCommand(customerId, fieldId, text, optionId), Ct);

    public Task<bool> DeactivateFieldAsync(Guid fieldId) =>
        new DeactivateCustomerFieldHandler(Fields, UnitOfWork).HandleAsync(new DeactivateCustomerFieldCommand(fieldId), Ct);

    public Task<bool> DeactivateOptionAsync(Guid fieldId, Guid optionId) =>
        new DeactivateFieldOptionHandler(Fields, UnitOfWork).HandleAsync(new DeactivateFieldOptionCommand(fieldId, optionId), Ct);

    public ValueTask DisposeAsync() => Db.DisposeAsync();
}
