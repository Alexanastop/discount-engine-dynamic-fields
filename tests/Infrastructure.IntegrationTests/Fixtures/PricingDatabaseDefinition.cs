namespace Infrastructure.IntegrationTests.Fixtures;

/// <summary>All database tests share one database, created once per test run.</summary>
[CollectionDefinition(Name)]
public sealed class PricingDatabaseDefinition : ICollectionFixture<PricingDatabaseFixture>
{
    public const string Name = "Pricing database";
}
