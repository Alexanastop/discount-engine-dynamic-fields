namespace Infrastructure.IntegrationTests.Fixtures;

/// <summary>All database tests share one database, created once per test run.</summary>
[CollectionDefinition(Name)]
public sealed class DatabaseDefinition : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "Database";
}
