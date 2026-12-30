using System.Collections.Concurrent;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Clock;
using Xunit;

namespace AspDeck.Tests.Testing;

public sealed class RamTurnsTests
{
    [Theory]
    [InlineData("free turn")]
    [InlineData("turn that is over")]
    public async Task GivesTurnToOneOfSeveralWhoAskAtOnce(string turn)
    {
        var winners = new ConcurrentQueue<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var turns = new RamTurns();
            if (turn == "turn that is over")
                await turns.Take(
                    "reminders",
                    Guid.NewGuid(),
                    TimeSpan.Zero
                );
            using var gate = new Barrier(8);
            var racers =
                Enumerable.Range(0, 8)
                    .Select(_ =>
                        Task.Factory.StartNew(
                            async () =>
                            {
                                gate.SignalAndWait();
                                if (
                                    await turns.Take(
                                        "reminders",
                                        Guid.NewGuid(),
                                        TimeSpan.FromDays(1)
                                    )
                                )
                                    winners.Enqueue(round);
                            },
                            TaskCreationOptions.LongRunning
                        ).Unwrap()
                    ).ToArray();
            await Task.WhenAll(racers);
        }

        Assert.Equal(
            Enumerable.Range(0, 20),
            winners
        );
    }

    [Theory]
    [InlineData(59, false)]
    [InlineData(60, true)]
    public async Task EndsTurnByGivenClock(int seconds, bool taken)
    {
        var now = DateTimeOffset.UnixEpoch;
        var turns = new RamTurns(new GivenWallClock(() => now));
        await turns.Take(
            "reminders",
            Guid.NewGuid(),
            TimeSpan.FromMinutes(1)
        );
        now += TimeSpan.FromSeconds(seconds);

        Assert.Equal(
            taken,
            await turns.Take(
                "reminders",
                Guid.NewGuid(),
                TimeSpan.FromMinutes(1)
            )
        );
    }

    [Fact]
    public async Task GivesTurnAgainToItsHolder()
    {
        var turns = new RamTurns();
        var holder = Guid.NewGuid();
        await turns.Take(
            "reminders",
            holder,
            TimeSpan.FromDays(1)
        );

        Assert.True(
            await turns.Take(
                "reminders",
                holder,
                TimeSpan.FromDays(1)
            )
        );
    }

    [Theory]
    [InlineData(10, 39, false)]
    [InlineData(10, 40, true)]
    [InlineData(90, 119, false)]
    [InlineData(90, 120, true)]
    public async Task BeginsNewSpanAsHolderAsksAgain(int newSpan, int secondsAfterStart, bool taken)
    {
        var now = DateTimeOffset.UnixEpoch;
        var turns = new RamTurns(new GivenWallClock(() => now));
        var holder = Guid.NewGuid();
        await turns.Take(
            "reminders",
            holder,
            TimeSpan.FromSeconds(60)
        );
        now += TimeSpan.FromSeconds(30);
        await turns.Take(
            "reminders",
            holder,
            TimeSpan.FromSeconds(newSpan)
        );
        now = DateTimeOffset.UnixEpoch.AddSeconds(secondsAfterStart);

        Assert.Equal(
            taken,
            await turns.Take(
                "reminders",
                Guid.NewGuid(),
                TimeSpan.FromMinutes(1)
            )
        );
    }

    [Fact]
    public async Task TakesTurnBackBySpanOfZero()
    {
        var turns = new RamTurns();
        var holder = Guid.NewGuid();
        await turns.Take(
            "reminders",
            holder,
            TimeSpan.FromDays(1)
        );
        await turns.Take(
            "reminders",
            holder,
            TimeSpan.Zero
        );

        Assert.True(
            await turns.Take(
                "reminders",
                Guid.NewGuid(),
                TimeSpan.FromDays(1)
            )
        );
    }

    [Fact]
    public async Task HasTurnForEachName()
    {
        var turns = new RamTurns();
        await turns.Take(
            "reminders",
            Guid.NewGuid(),
            TimeSpan.FromDays(1)
        );

        Assert.True(
            await turns.Take(
                "invitations",
                Guid.NewGuid(),
                TimeSpan.FromDays(1)
            )
        );
    }

    [Fact]
    public async Task EndsOnSignalOfCancel() => await
        Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            new RamTurns()
                .Take(
                    "reminders",
                    Guid.NewGuid(),
                    TimeSpan.FromDays(1),
                    new CancellationToken(true)
                )
        );

    [Fact]
    public async Task KeepsTurnOfDailyReminderAfterStop()
    {
        var turns = new RamTurns();
        var sent = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    () => sent.TrySetResult(),
                    turns
                )
            );
        await app.StartAsync();
        await sent.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        await app.StopAsync();

        Assert.False(
            await turns.Take(
                "reminders",
                Guid.NewGuid(),
                TimeSpan.FromDays(1)
            )
        );
    }
}
