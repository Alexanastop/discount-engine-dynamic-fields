namespace CustomerFields.Tests.Fakes;

/// <summary>A clock that always says the same time, so tests can check the exact time of a change.</summary>
internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
