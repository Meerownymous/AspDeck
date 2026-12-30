using System.Runtime.CompilerServices;

namespace AspDeck.Testing;

/// <summary>
/// Clock that jumps to the end of each wait.
/// </summary>
// Its local time is UTC on every machine.
// It jumps for the first tick of a timer alone. Further ones come by the clock of the machine.
public sealed class JumpingClock(DateTimeOffset start) : TimeProvider
{
    private readonly StrongBox<long> jumpedTicks = new();

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override long TimestampFrequency => TimeSpan.TicksPerSecond;

    public override long GetTimestamp() => Interlocked.Read(ref jumpedTicks.Value);

    public override DateTimeOffset GetUtcNow() =>
        start
            .ToUniversalTime()
            .AddTicks(GetTimestamp());

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var timer =
            new JumpingTimer(
                base.CreateTimer(callback, state, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan),
                wait => Interlocked.Add(ref jumpedTicks.Value, wait.Ticks)
            );
        timer.Change(dueTime, period);
        return timer;
    }

    private sealed class JumpingTimer(ITimer inner, Action<TimeSpan> jump) : ITimer
    {
        public bool Change(TimeSpan dueTime, TimeSpan period)
        {
            var alive = inner.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
            if (alive && dueTime > TimeSpan.Zero)
                jump(dueTime);
            return
                alive
                && inner.Change(
                    dueTime > TimeSpan.Zero ? TimeSpan.Zero : dueTime,
                    period
                );
        }

        public void Dispose() => inner.Dispose();

        public ValueTask DisposeAsync() => inner.DisposeAsync();
    }
}
