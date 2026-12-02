namespace CustomerFields.Tests.Fakes;

/// <summary>
/// The repositories and the unit of work in memory, so handler tests need no database. Like EF Core, it hands
/// out the instances it stores, so a handler's changes are visible here; and like a database, what a handler
/// adds only counts once saved.
/// </summary>
internal sealed class InMemoryCustomerFields : ICustomerFieldRepository, ICustomerFieldValueRepository, IUnitOfWork
{
    private readonly List<CustomerField> _fields = [];
    private readonly List<CustomerFieldValue> _values = [];
    private readonly List<object> _added = [];

    public IReadOnlyList<CustomerField> Fields => _fields;

    public IReadOnlyList<CustomerFieldValue> Values => _values;

    /// <summary>How many times a handler saved.</summary>
    public int SaveCount { get; private set; }

    /// <summary>A field that is already in the database.</summary>
    public T Seed<T>(T field)
        where T : CustomerField
    {
        _fields.Add(field);
        return field;
    }

    public Task<CustomerField?> FindAsync(Guid fieldId, CancellationToken cancellationToken) =>
        Task.FromResult(_fields.Find(field => field.Id == fieldId));

    // Like SQL Server's default collation, and so the unique index on the name: case doesn't matter
    public Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken) =>
        Task.FromResult(_fields.Exists(field => string.Equals(field.Name, name, StringComparison.OrdinalIgnoreCase)));

    public void Add(CustomerField field) => _added.Add(field);

    public Task<CustomerFieldValue?> FindAsync(Guid customerId, Guid fieldId, CancellationToken cancellationToken) =>
        Task.FromResult(_values.Find(value => value.CustomerId == customerId && value.FieldId == fieldId));

    public void Add(CustomerFieldValue value) => _added.Add(value);

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        _fields.AddRange(_added.OfType<CustomerField>());
        _values.AddRange(_added.OfType<CustomerFieldValue>());
        _added.Clear();
        SaveCount++;
        return Task.CompletedTask;
    }
}
