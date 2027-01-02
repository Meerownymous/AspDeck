namespace Shop.Tests;

/// <summary>
/// Clock on which only waits of one length end.
/// </summary>
public sealed class WaitFilteringClock(TimeSpan wait, TimeProvider inner) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => inner.LocalTimeZone;

    public override long TimestampFrequency => inner.TimestampFrequency;

    public override long GetTimestamp() => inner.GetTimestamp();

    public override DateTimeOffset GetUtcNow() => inner.GetUtcNow();

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period) =>
        inner.CreateTimer(
            callback,
            state,
            dueTime == wait ? dueTime : Timeout.InfiniteTimeSpan,
            period
        );
}
