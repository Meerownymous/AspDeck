using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Clock;
using AspDeck.Tests.Logger;
using AspDeck.Tests.Turn;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class TurnTakingTests
{
    [Fact]
    public async Task WorksOnceInTwoApps()
    {
        var runs = new ConcurrentQueue<string>();
        var firstWait = new TaskCompletionSource();
        var secondWait = new TaskCompletionSource();
        var turns = new RamTurns();
        using var first =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    _ =>
                    {
                        runs.Enqueue("first");
                        return Task.CompletedTask;
                    },
                    new WaitChangingClock(wait =>
                    {
                        if (wait == TimeSpan.FromDays(1))
                            firstWait.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                ).WithTurns(turns)
            );
        using var second =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    _ =>
                    {
                        runs.Enqueue("second");
                        return Task.CompletedTask;
                    },
                    new WaitChangingClock(wait =>
                    {
                        if (wait == TimeSpan.FromDays(1) || wait == TimeSpan.FromMinutes(1))
                            secondWait.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                ).WithTurns(turns)
            );
        await first.StartAsync();
        await firstWait.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        await second.StartAsync();
        await secondWait.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(["first"], runs);
    }

    [Fact]
    public async Task WorksOnceIfAppsAskAtOnce()
    {
        var runs = new ConcurrentQueue<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var asking = new CountdownEvent(4);
            using var answered = new CountdownEvent(4);
            var ramTurns = new RamTurns();
            var turns =
                new AsTurns(async (name, holder, span, cancel) =>
                {
                    if (gate.Task.IsCompleted is false)
                        asking.Signal();
                    await gate.Task;
                    return await ramTurns.Take(name, holder, span, cancel);
                });
            var apps =
                Enumerable.Range(0, 4)
                    .Select(_ =>
                        new TestedApp(
                            new Cycle(
                                "reminders",
                                TimeSpan.FromDays(1),
                                _ =>
                                {
                                    runs.Enqueue(round);
                                    return Task.CompletedTask;
                                },
                                new WaitChangingClock(wait =>
                                {
                                    if (wait == TimeSpan.FromDays(1) || wait == TimeSpan.FromMinutes(1))
                                        answered.Signal();
                                    return Timeout.InfiniteTimeSpan;
                                })
                            ).WithTurns(turns)
                        )
                    ).ToArray();
            foreach (var app in apps)
                await app.StartAsync();
            using var limit =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(10)
                );
            asking.Wait(limit.Token);
            gate.SetResult();
            answered.Wait(limit.Token);
            foreach (var app in apps)
                app.Dispose();
        }

        Assert.Equal(
            Enumerable.Range(0, 20),
            runs
        );
    }

    [Fact]
    public async Task TakesTurnOfCrashedServer()
    {
        var now = new DateTimeOffset(2026, 1, 10, 3, 0, 0, TimeSpan.Zero);
        var steps = new ConcurrentQueue<string>();
        var run = new TaskCompletionSource();
        var turns = new RamTurns(new GivenWallClock(() => now));
        await turns.Take(
            "reminders",
            Guid.NewGuid(),
            TimeSpan.FromMinutes(3)
        );
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    _ =>
                    {
                        steps.Enqueue("run");
                        run.TrySetResult();
                        return new TaskCompletionSource().Task;
                    },
                    new WaitChangingClock(wait =>
                    {
                        if (run.Task.IsCompleted is false)
                            steps.Enqueue($"{wait}");
                        now += wait;
                        return run.Task.IsCompleted ? Timeout.InfiniteTimeSpan : TimeSpan.Zero;
                    })
                ).WithTurns(turns)
            );
        await app.StartAsync();
        await run.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(
            ["00:01:00", "00:01:00", "00:01:00", "run"],
            steps.Where(step => step != "08:00:00")
        );
    }

    [Theory]
    [InlineData("1.00:00:00", "00:01:00")]
    [InlineData("00:00:10", "00:00:10")]
    public async Task AsksAgainAfterMinuteOrShorterPause(string pause, string wait)
    {
        var firstWait = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.Parse(pause),
                    _ => Task.CompletedTask,
                    new WaitChangingClock(time =>
                    {
                        firstWait.TrySetResult($"{time}");
                        return Timeout.InfiniteTimeSpan;
                    })
                ).WithTurns(
                    new AsTurns((_, _, _, _) => Task.FromResult(false))
                )
            );
        await app.StartAsync();

        Assert.Equal(
            wait,
            await firstWait.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public async Task KeepsTurnWhileWorkIsSlow()
    {
        var now = new DateTimeOffset(2026, 1, 10, 3, 0, 0, TimeSpan.Zero);
        var twoDays = new TaskCompletionSource();
        var waits = new ConcurrentQueue<TimeSpan>();
        var turns = new RamTurns(new GivenWallClock(() => now));
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    _ => new TaskCompletionSource().Task,
                    new WaitChangingClock(wait =>
                    {
                        waits.Enqueue(wait);
                        if (waits.Count == 7)
                            twoDays.TrySetResult();
                        else if (waits.Count < 7)
                            now += wait;
                        return waits.Count < 7 ? TimeSpan.Zero : Timeout.InfiniteTimeSpan;
                    })
                ).WithTurns(turns)
            );
        await app.StartAsync();
        await twoDays.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.False(
            await turns.Take(
                "reminders",
                Guid.NewGuid(),
                TimeSpan.FromDays(1)
            )
        );
    }

    [Theory]
    [InlineData("1.00:00:00", "1.00:00:00")]
    [InlineData("00:00:10", "00:01:00")]
    public async Task KeepsTurnForPauseBehindWork(string pause, string span)
    {
        var steps = new ConcurrentQueue<string>();
        var secondTake = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.Parse(pause),
                    () => steps.Enqueue("run")
                ).WithTurns(
                    new AsTurns((name, _, time, _) =>
                    {
                        steps.Enqueue($"{name} {time}");
                        if (steps.Count == 3)
                            secondTake.TrySetResult();
                        return Task.FromResult(true);
                    })
                )
            );
        await app.StartAsync();
        await secondTake.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(
            [$"reminders {span}", "run", $"reminders {pause}"],
            steps
        );
    }

    [Fact]
    public async Task WorksAgainAheadOfEndOfOwnTurn()
    {
        var now = new DateTimeOffset(2026, 1, 10, 3, 0, 0, TimeSpan.Zero);
        var runs = new ConcurrentQueue<string>();
        var secondRun = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    _ =>
                    {
                        runs.Enqueue("run");
                        if (runs.Count == 2)
                            secondRun.TrySetResult("second run");
                        return Task.CompletedTask;
                    },
                    new WaitChangingClock(wait =>
                        wait == TimeSpan.FromDays(1) ? TimeSpan.Zero : Timeout.InfiniteTimeSpan
                    )
                ).WithTurns(
                    new RamTurns(new GivenWallClock(() => now))
                )
            );
        await app.StartAsync();

        Assert.Equal(
            "second run",
            await secondRun.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public async Task StopsWorkThatLostItsTurn()
    {
        var messages = new ConcurrentQueue<string>();
        var takes = new ConcurrentQueue<string>();
        var pause = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(
                            new MessageNotingLogger(messages)
                        )
                    )
                ),
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    cancel => Task.Delay(Timeout.InfiniteTimeSpan, cancel),
                    new WaitChangingClock(wait =>
                    {
                        if (wait == TimeSpan.FromDays(1))
                            pause.TrySetResult();
                        return wait == TimeSpan.FromDays(1) ? Timeout.InfiniteTimeSpan : TimeSpan.Zero;
                    })
                ).WithTurns(
                    new AsTurns((_, _, _, _) =>
                    {
                        takes.Enqueue("take");
                        return Task.FromResult(takes.Count == 1);
                    })
                )
            );
        await app.StartAsync();
        await pause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(
            ["Warning: The cycle reminders lost its turn, so its work was told to stop. "],
            messages.Where(message => message.Contains("reminders"))
        );
    }

    [Fact]
    public async Task WorksOnIfTurnsFailMeanwhile()
    {
        var takes = new ConcurrentQueue<string>();
        var thirdTake = new TaskCompletionSource();
        var stopped = new TaskCompletionSource<bool>();
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    async cancel =>
                    {
                        await thirdTake.Task;
                        stopped.TrySetResult(cancel.IsCancellationRequested);
                    },
                    new WaitChangingClock(_ => takes.Count < 3 ? TimeSpan.Zero : Timeout.InfiniteTimeSpan)
                ).WithTurns(
                    new AsTurns((_, _, _, _) =>
                    {
                        takes.Enqueue("take");
                        if (takes.Count == 3)
                            thirdTake.TrySetResult();
                        return takes.Count == 2 ? throw new TimeoutException() : Task.FromResult(true);
                    })
                )
            );
        await app.StartAsync();

        Assert.False(
            await stopped.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public async Task LogsFailedTurnsAndAsksAgain()
    {
        var steps = new ConcurrentQueue<string>();
        var run = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(
                            new MessageNotingLogger(steps)
                        )
                    )
                ),
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    _ =>
                    {
                        steps.Enqueue("reminders run");
                        run.TrySetResult();
                        return Task.CompletedTask;
                    },
                    new WaitChangingClock(wait =>
                        wait == TimeSpan.FromMinutes(1) ? TimeSpan.Zero : Timeout.InfiniteTimeSpan
                    )
                ).WithTurns(
                    new AsTurns((_, _, _, _) =>
                        steps.Any(step => step.StartsWith("Error"))
                            ? Task.FromResult(true)
                            : throw new TimeoutException()
                    )
                )
            );
        await app.StartAsync();
        await run.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(
            ["Error: The cycle reminders could not ask for its turn. System.TimeoutException", "reminders run"],
            steps
                .Where(step => step.Contains("reminders"))
                .Select(step => step.Split(':', 3) is [var level, var text, ..] ? $"{level}:{text}" : step)
        );
    }

    [Fact]
    public async Task StopsWorkIfTurnsFailTwice()
    {
        var takes = new ConcurrentQueue<string>();
        var stopped = new TaskCompletionSource<int>();
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    async cancel =>
                    {
                        await Record.ExceptionAsync(() => Task.Delay(Timeout.InfiniteTimeSpan, cancel));
                        stopped.TrySetResult(takes.Count);
                    },
                    new WaitChangingClock(wait =>
                        wait == TimeSpan.FromHours(8) ? TimeSpan.Zero : Timeout.InfiniteTimeSpan
                    )
                ).WithTurns(
                    new AsTurns((_, _, _, _) =>
                    {
                        takes.Enqueue("take");
                        return takes.Count == 1 ? Task.FromResult(true) : throw new TimeoutException();
                    })
                )
            );
        await app.StartAsync();

        Assert.Equal(
            3,
            await stopped.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public async Task AsksAgainIfNoAnswerComes()
    {
        var takes = new ConcurrentQueue<string>();
        var run = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    _ =>
                    {
                        run.TrySetResult("run");
                        return Task.CompletedTask;
                    },
                    new WaitChangingClock(wait =>
                        wait <= TimeSpan.FromMinutes(1) ? TimeSpan.Zero : Timeout.InfiniteTimeSpan
                    )
                ).WithTurns(
                    new AsTurns((_, _, _, _) =>
                    {
                        takes.Enqueue("take");
                        return takes.Count == 1 ? new TaskCompletionSource<bool>().Task : Task.FromResult(true);
                    })
                )
            );
        await app.StartAsync();

        Assert.Equal(
            "run",
            await run.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task GivesTurnBackIfStopComesAheadOfWork(bool throws)
    {
        var steps = new ConcurrentQueue<string>();
        var asked = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(
                            new MessageNotingLogger(steps)
                        )
                    )
                ),
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    () => steps.Enqueue("reminders run")
                ).WithTurns(
                    new AsTurns(async (name, _, span, cancel) =>
                    {
                        steps.Enqueue($"{name} {span}");
                        asked.TrySetResult();
                        if (span > TimeSpan.Zero)
                            await Record.ExceptionAsync(() => Task.Delay(Timeout.InfiniteTimeSpan, cancel));
                        return throws ? throw new OperationCanceledException(cancel) : true;
                    })
                )
            );
        await app.StartAsync();
        await asked.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        await app.StopAsync()
            .WaitAsync(
                TimeSpan.FromSeconds(10)
            );

        Assert.Equal(
            ["reminders 1.00:00:00", "reminders 00:00:00"],
            steps
                .Where(step => step.StartsWith("reminders"))
        );
    }

    [Fact]
    public async Task KeepsTurnForPauseThoughAppStops()
    {
        var spans = new ConcurrentQueue<string>();
        var beginning = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    async cancel =>
                    {
                        beginning.TrySetResult();
                        await Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                    }
                ).WithTurns(
                    new AsTurns((_, _, span, cancel) =>
                    {
                        cancel.ThrowIfCancellationRequested();
                        spans.Enqueue($"{span}");
                        return Task.FromResult(true);
                    })
                )
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        await app.StopAsync()
            .WaitAsync(
                TimeSpan.FromSeconds(10)
            );

        Assert.Equal(["1.00:00:00", "1.00:00:00"], spans);
    }

    [Theory]
    [InlineData("turns last", "00:05:00 turn")]
    [InlineData("delay last", "00:05:00 turn")]
    [InlineData("two turns", "turn")]
    [InlineData("turns in constructor first", "turn")]
    [InlineData("other environment", "run")]
    public async Task GoesWithOtherFeatures(string form, string steps)
    {
        var allSteps = new ConcurrentQueue<string>();
        var end = new TaskCompletionSource();
        var delay = TimeSpan.FromMinutes(5);
        var turns =
            new AsTurns((_, _, _, _) =>
            {
                allSteps.Enqueue("turn");
                end.TrySetResult();
                return new TaskCompletionSource<bool>().Task;
            });
        var cycle =
            new Cycle(
                "reminders",
                TimeSpan.FromDays(1),
                _ =>
                {
                    allSteps.Enqueue("run");
                    end.TrySetResult();
                    return new TaskCompletionSource().Task;
                },
                new WaitChangingClock(
                    new JumpingClock(new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero)),
                    wait =>
                    {
                        if (wait > TimeSpan.FromMinutes(1))
                            allSteps.Enqueue($"{wait}");
                        return wait > TimeSpan.FromMinutes(1) ? wait : Timeout.InfiniteTimeSpan;
                    }
                )
            );
        using var app =
            new TestedApp(
                form switch
                {
                    "turns last" =>
                        cycle
                            .FirstRunAfter(delay)
                            .WithTurns(turns),
                    "delay last" =>
                        cycle
                            .WithTurns(turns)
                            .FirstRunAfter(delay),
                    "two turns" =>
                        cycle
                            .WithTurns(new RamTurns())
                            .WithTurns(turns),
                    "turns in constructor first" =>
                        new Cycle(
                            "reminders",
                            TimeSpan.FromDays(1),
                            () => allSteps.Enqueue("run"),
                            new RamTurns()
                        ).WithTurns(turns),
                    _ =>
                        new Cycle(
                            cycle,
                            new TurnTaking(turns)
                                .In("Moon")
                        )
                }
            );
        await app.StartAsync();
        await end.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(
            steps,
            string.Join(" ", allSteps)
        );
    }
}
