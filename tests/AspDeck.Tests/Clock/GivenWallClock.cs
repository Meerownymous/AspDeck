namespace AspDeck.Tests.Clock;

/// <summary>
/// Clock that shows the given date and time.
/// </summary>
public sealed class GivenWallClock(Func<DateTimeOffset> now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now();
}
