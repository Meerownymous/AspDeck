using AspDeck.Testing;
using Xunit;

namespace AspDeck.Tests.Testing;

public sealed class JumpingClockTests
{
    [Fact]
    public async Task JumpsToEndOfWait()
    {
        var start = new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);
        var clock = new JumpingClock(start);
        await Task
            .Delay(
                TimeSpan.FromDays(1),
                clock
            ).WaitAsync(
                TimeSpan.FromSeconds(10)
            );

        Assert.Equal(
            start.AddDays(1),
            clock.GetUtcNow()
        );
    }

    [Fact]
    public async Task MeasuresWait()
    {
        var clock = new JumpingClock(DateTimeOffset.UnixEpoch);
        var begin = clock.GetTimestamp();
        await Task
            .Delay(
                TimeSpan.FromMinutes(1),
                clock
            ).WaitAsync(
                TimeSpan.FromSeconds(10)
            );

        Assert.Equal(
            TimeSpan.FromMinutes(1),
            clock.GetElapsedTime(begin)
        );
    }

    [Fact]
    public void ShowsUtcForStartWithOffset() =>
        Assert.Equal(
            "2026-01-10T00:00:00.0000000+00:00",
            $"{new JumpingClock(DateTimeOffset.Parse("2026-01-10T02:00:00+02:00")).GetUtcNow():O}"
        );

    [Fact]
    public void HasUtcAsLocalTimeZone() =>
        Assert.Same(
            TimeZoneInfo.Utc,
            new JumpingClock(DateTimeOffset.UnixEpoch).LocalTimeZone
        );

    [Theory]
    [InlineData(0)]
    [InlineData(Timeout.Infinite)]
    public async Task StandsStillWithoutWait(int milliseconds)
    {
        var clock = new JumpingClock(DateTimeOffset.UnixEpoch);
        await using var timer =
            clock.CreateTimer(
                _ => { },
                clock,
                TimeSpan.FromMilliseconds(milliseconds),
                Timeout.InfiniteTimeSpan
            );

        Assert.Equal(DateTimeOffset.UnixEpoch, clock.GetUtcNow());
    }

    [Fact]
    public async Task NeverEndsInfiniteWait()
    {
        var end = new TaskCompletionSource();
        await using var timer =
            new JumpingClock(DateTimeOffset.UnixEpoch)
                .CreateTimer(
                    _ => end.TrySetResult(),
                    end,
                    Timeout.InfiniteTimeSpan,
                    Timeout.InfiniteTimeSpan
                );
        await Task.Delay(100);

        Assert.False(end.Task.IsCompleted);
    }

    [Fact]
    public async Task JumpsToEndOfChangedWait()
    {
        var clock = new JumpingClock(DateTimeOffset.UnixEpoch);
        var end = new TaskCompletionSource<DateTimeOffset>();
        await using var timer =
            clock.CreateTimer(
                _ => end.TrySetResult(clock.GetUtcNow()),
                clock,
                Timeout.InfiniteTimeSpan,
                Timeout.InfiniteTimeSpan
            );
        timer.Change(
            TimeSpan.FromHours(1),
            Timeout.InfiniteTimeSpan
        );

        Assert.Equal(
            DateTimeOffset.UnixEpoch.AddHours(1),
            await end.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public void StandsStillForDisposedTimer()
    {
        var clock = new JumpingClock(DateTimeOffset.UnixEpoch);
        var timer =
            clock.CreateTimer(
                _ => { },
                clock,
                Timeout.InfiniteTimeSpan,
                Timeout.InfiniteTimeSpan
            );
        timer.Dispose();
        timer.Change(
            TimeSpan.FromHours(1),
            Timeout.InfiniteTimeSpan
        );

        Assert.Equal(DateTimeOffset.UnixEpoch, clock.GetUtcNow());
    }

    [Fact]
    public async Task JumpsOnceForTimerThatRepeats()
    {
        var clock = new JumpingClock(DateTimeOffset.UnixEpoch);
        var period = TimeSpan.FromMilliseconds(10);
        using var timer = new PeriodicTimer(period, clock);
        foreach (var _ in Enumerable.Range(0, 3))
            await timer
                .WaitForNextTickAsync()
                .AsTask()
                .WaitAsync(
                    TimeSpan.FromSeconds(10)
                );

        Assert.Equal(
            DateTimeOffset.UnixEpoch + period,
            clock.GetUtcNow()
        );
    }

    [Fact]
    public async Task KeepsEachJumpOfSeveralThreads()
    {
        var times = new List<TimeSpan>();
        foreach (var _ in Enumerable.Range(0, 20))
        {
            var clock = new JumpingClock(DateTimeOffset.UnixEpoch);
            using var gate = new Barrier(4);
            await Task.WhenAll(
                Enumerable.Range(0, 4)
                    .Select(_ =>
                        Task.Factory.StartNew(
                            () =>
                            {
                                gate.SignalAndWait();
                                foreach (var _ in Enumerable.Range(0, 1000))
                                    clock
                                        .CreateTimer(
                                            _ => { },
                                            clock,
                                            TimeSpan.FromSeconds(1),
                                            Timeout.InfiniteTimeSpan
                                        ).Dispose();
                            },
                            TaskCreationOptions.LongRunning
                        )
                    )
            );
            times.Add(clock.GetUtcNow() - DateTimeOffset.UnixEpoch);
        }

        Assert.Equal(
            Enumerable.Repeat(
                TimeSpan.FromSeconds(4000),
                20
            ),
            times
        );
    }
}
