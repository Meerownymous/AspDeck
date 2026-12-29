using System.Runtime.CompilerServices;

namespace AspDeck.Tests.Clock;

/// <summary>
/// Clock that jumps to the end of each wait, or a bit ahead of it.
/// </summary>
public sealed class JumpingClock(DateTimeOffset start, TimeSpan earliness) : TimeProvider
{
    private readonly StrongBox<DateTimeOffset> now = new(start);

    /// <summary>
    /// Clock whose waits end in time.
    /// </summary>
    public JumpingClock(DateTimeOffset start) : this(start, TimeSpan.Zero)
    { }

    public override DateTimeOffset GetUtcNow() => now.Value;

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        now.Value += dueTime > earliness ? dueTime - earliness : dueTime;
        return base.CreateTimer(callback, state, TimeSpan.Zero, period);
    }
}
