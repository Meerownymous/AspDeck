using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Clock;
using AspDeck.Tests.Turn;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class CycleAtFixedTimesTests
{
    [Theory]
    [InlineData("daily", "01-10 03:00,01-11 03:00,01-12 03:00")]
    [InlineData("weekly", "01-12 03:00,01-19 03:00,01-26 03:00")]
    [InlineData("monthly", "02-01 03:00,03-01 03:00,04-01 03:00")]
    [InlineData("quarterly", "04-01 03:00,07-01 03:00,10-01 03:00")]
    [InlineData("late start", "01-11 03:00,01-12 03:00,01-13 03:00")]
    [InlineData("last one", "01-10 05:00,01-11 05:00,01-12 05:00")]
    public async Task RunsAtItsTimes(string form, string moments)
    {
        var runs = new ConcurrentQueue<string>();
        var thirdRun = new TaskCompletionSource();
        var clock = new JumpingClock(new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero));
        var night = new TimeOnly(3, 0);
        var cycle =
            new Cycle(
                "reminders",
                _ =>
                {
                    runs.Enqueue($"{clock.GetUtcNow():MM-dd HH:mm}");
                    if (runs.Count == 3)
                        thirdRun.TrySetResult();
                    return Task.CompletedTask;
                },
                clock
            );
        using var app =
            new TestedApp(
                form switch
                {
                    "daily" => cycle.DailyAt(night, TimeZoneInfo.Utc),
                    "weekly" => cycle.WeeklyAt(DayOfWeek.Monday, night, TimeZoneInfo.Utc),
                    "monthly" => cycle.MonthlyAt(1, night, TimeZoneInfo.Utc),
                    "quarterly" => cycle.At("0 3 1 4,7,10 *", TimeZoneInfo.Utc),
                    "late start" =>
                        cycle
                            .DailyAt(night, TimeZoneInfo.Utc)
                            .FirstRunAfter(TimeSpan.FromHours(4)),
                    _ =>
                        cycle
                            .DailyAt(night, TimeZoneInfo.Utc)
                            .At("0 5 * * *", TimeZoneInfo.Utc)
                }
            );
        await app.StartAsync();
        await thirdRun.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            moments.Split(','),
            runs.Take(3)
        );
    }

    [Fact]
    public async Task LeavesOutTimesDuringWork()
    {
        var runs = new ConcurrentQueue<string>();
        var secondRun = new TaskCompletionSource();
        var clock = new JumpingClock(new DateTimeOffset(2026, 1, 10, 0, 30, 0, TimeSpan.Zero));
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    async _ =>
                    {
                        runs.Enqueue($"{clock.GetUtcNow():HH:mm}");
                        if (runs.Count == 2)
                            secondRun.TrySetResult();
                        await Task.Delay(
                            TimeSpan.FromMinutes(150),
                            clock
                        );
                    },
                    clock
                ).At("0 * * * *", TimeZoneInfo.Utc)
            );
        await app.StartAsync();
        await secondRun.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            ["01:00", "04:00"],
            runs.Take(2)
        );
    }

    [Fact]
    public async Task RunsOnceIfClockGoesBack()
    {
        var time = new DateTimeOffset(2026, 1, 10, 3, 0, 0, TimeSpan.Zero);
        var runs = new ConcurrentQueue<string>();
        var firstWait = new TaskCompletionSource<TimeSpan>();
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    _ =>
                    {
                        runs.Enqueue("run");
                        return Task.CompletedTask;
                    },
                    new WaitChangingClock(
                        new GivenWallClock(() => runs.IsEmpty ? time : time.AddSeconds(-1)),
                        wait =>
                        {
                            if (wait > TimeSpan.Zero)
                                firstWait.TrySetResult(wait);
                            return Timeout.InfiniteTimeSpan;
                        }
                    )
                ).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
            );
        await app.StartAsync();

        Assert.Equal(
            TimeSpan.FromHours(1),
            await firstWait.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Theory]
    [InlineData("signal")]
    [InlineData("task")]
    [InlineData("value task")]
    [InlineData("action")]
    public async Task RunsEachFormOfWork(string form)
    {
        var run = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Cycle(
                    form switch
                    {
                        "signal" =>
                            new Cycle(
                                "reminders",
                                _ =>
                                {
                                    run.TrySetResult(form);
                                    return Task.CompletedTask;
                                }
                            ),
                        "task" =>
                            new Cycle(
                                "reminders",
                                async () =>
                                {
                                    await Task.Yield();
                                    run.TrySetResult(form);
                                }
                            ),
                        "value task" =>
                            new Cycle(
                                "reminders",
                                () =>
                                {
                                    run.TrySetResult(form);
                                    return ValueTask.CompletedTask;
                                }
                            ),
                        _ => new Cycle("reminders", () => { run.TrySetResult(form); })
                    },
                    new DayPickingRunTimes(
                        _ => true,
                        TimeZoneInfo.Utc,
                        [
                            .. Enumerable.Range(0, 24 * 60 * 60)
                                .Select(second =>
                                    TimeOnly.MinValue.Add(TimeSpan.FromSeconds(second))
                                )
                        ]
                    )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            form,
            await run.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Theory]
    [InlineData("nothing", "The cycle reminders has no pause and no fixed times. ")]
    [InlineData("both", "The cycle reminders has a pause and fixed times. ")]
    [InlineData("pattern", "The cycle reminders has no valid times. The minute '61' is not valid in a cron pattern. ")]
    [InlineData("day", "The cycle reminders has no valid times. A monthly run cannot come on day 32. ")]
    [InlineData("other environment", "The cycle reminders has no pause and no fixed times. ")]
    public async Task StopsStartWithoutValidTimes(string form, string message)
    {
        var night = new TimeOnly(3, 0);
        var cycle = new Cycle("reminders", () => { });
        using var app =
            new TestedApp(
                form switch
                {
                    "nothing" => cycle,
                    "both" =>
                        new Cycle(
                            "reminders",
                            TimeSpan.FromDays(1),
                            () => { }
                        ).DailyAt(night, TimeZoneInfo.Utc),
                    "pattern" => cycle.At("61 3 * * *", TimeZoneInfo.Utc),
                    "day" => cycle.MonthlyAt(32, night, TimeZoneInfo.Utc),
                    _ =>
                        new Cycle(
                            cycle,
                            new DailyRunTime(night, TimeZoneInfo.Utc)
                                .In("Moon")
                        )
                }
            );

        Assert.StartsWith(
            message,
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())
            ).Message
        );
    }

    [Theory]
    [InlineData("taken", "ask 01:30:00,run,ask 01:30:00,wait 01:00:00")]
    [InlineData("refused", "ask 01:30:00,wait 01:00:00")]
    [InlineData("unanswered", "ask 01:30:00,wait 00:01:00,ask 01:30:00,run,ask 01:30:00,wait 01:00:00")]
    public async Task AsksForTurnAtItsTime(string answer, string steps)
    {
        var notes = new ConcurrentQueue<string>();
        var longWait = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    _ =>
                    {
                        notes.Enqueue("run");
                        return Task.CompletedTask;
                    },
                    new WaitChangingClock(
                        new JumpingClock(new DateTimeOffset(2026, 1, 10, 3, 0, 0, TimeSpan.Zero)),
                        wait =>
                        {
                            if (wait == TimeSpan.FromMinutes(1) || wait == TimeSpan.FromHours(1))
                                notes.Enqueue($"wait {wait}");
                            if (wait == TimeSpan.FromHours(1))
                                longWait.TrySetResult();
                            return wait == TimeSpan.FromMinutes(1) ? wait : Timeout.InfiniteTimeSpan;
                        }
                    )
                ).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
                    .WithTurns(
                        new AsTurns((_, _, span, _) =>
                        {
                            notes.Enqueue($"ask {TimeSpan.FromSeconds(Math.Round(span.TotalSeconds))}");
                            return
                                answer == "unanswered" && notes.Count == 1
                                    ? throw new TimeoutException()
                                    : Task.FromResult(answer != "refused");
                        })
                    )
            );
        await app.StartAsync();
        await longWait.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            steps.Split(','),
            notes
        );
    }

    [Fact]
    public async Task StopsAskingAfterAnHour()
    {
        var questions = new ConcurrentQueue<string>();
        var nextDay = new TaskCompletionSource();
        var clock = new JumpingClock(new DateTimeOffset(2026, 1, 10, 3, 0, 0, TimeSpan.Zero));
        using var app =
            new TestedApp(
                new Cycle("reminders", _ => Task.CompletedTask, clock)
                    .DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
                    .WithTurns(
                        new AsTurns((_, _, _, _) =>
                        {
                            questions.Enqueue($"{clock.GetUtcNow():dd HH:mm}");
                            if (clock.GetUtcNow().Day == 11)
                                nextDay.TrySetResult();
                            throw new TimeoutException();
                        })
                    )
            );
        await app.StartAsync();
        await nextDay.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            ["10 03:59", "10 04:00", "11 03:00"],
            questions
                .Skip(59)
                .Take(3)
        );
    }

    [Fact]
    public async Task KeepsTimeOfFirstRun()
    {
        var run = new TaskCompletionSource<string>();
        var clock =
            new WaitChangingClock(
                new JumpingClock(new DateTimeOffset(2026, 1, 10, 2, 0, 0, TimeSpan.Zero)),
                wait => wait > TimeSpan.Zero ? wait + TimeSpan.FromMilliseconds(1) : wait
            );
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    _ =>
                    {
                        run.TrySetResult($"{clock.GetUtcNow():dd HH:mm}");
                        return Task.CompletedTask;
                    },
                    clock
                ).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
                    .FirstRunAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
            );
        await app.StartAsync();

        Assert.Equal(
            "10 03:00",
            await run.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task LeavesOutTimeThatServerSleptThrough()
    {
        var run = new TaskCompletionSource<string>();
        var clock =
            new WaitChangingClock(
                new JumpingClock(new DateTimeOffset(2026, 1, 10, 2, 30, 0, TimeSpan.Zero)),
                wait => wait == TimeSpan.FromMinutes(30) ? TimeSpan.FromMinutes(310) : wait
            );
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    _ =>
                    {
                        run.TrySetResult($"{clock.GetUtcNow():dd}");
                        return Task.CompletedTask;
                    },
                    clock
                ).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
            );
        await app.StartAsync();

        Assert.Equal(
            "11",
            await run.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task KeepsTurnIfClockGoesBack()
    {
        var time = new DateTimeOffset(2026, 1, 10, 3, 0, 0, TimeSpan.Zero);
        var spans = new ConcurrentQueue<TimeSpan>();
        var worked = false;
        var secondTake = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    _ =>
                    {
                        worked = true;
                        return Task.CompletedTask;
                    },
                    new WaitChangingClock(
                        new GivenWallClock(() => worked ? time.AddSeconds(-1) : time),
                        _ => Timeout.InfiniteTimeSpan
                    )
                ).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
                    .WithTurns(
                        new AsTurns((_, _, span, _) =>
                        {
                            spans.Enqueue(span);
                            if (spans.Count == 2)
                                secondTake.TrySetResult();
                            return Task.FromResult(true);
                        })
                    )
            );
        await app.StartAsync();
        await secondTake.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            [
                TimeSpan.FromMinutes(90),
                TimeSpan.FromMinutes(90)
            ],
            spans
        );
    }

    [Theory]
    [InlineData("* * * * *", 40)]
    [InlineData("0 3 * * *", 5000)]
    public async Task RunsOnceInTwoAppsWithDifferentClocks(string pattern, int secondsApart)
    {
        var runs = new ConcurrentQueue<string>();
        var time = new DateTimeOffset(2026, 1, 10, 3, 0, 0, TimeSpan.Zero);
        var storageTime = time;
        var turns = new RamTurns(new GivenWallClock(() => storageTime));
        var firstWait = new TaskCompletionSource();
        var secondWait = new TaskCompletionSource();
        var cycle =
            (string app, TaskCompletionSource nextWait) =>
                new Cycle(
                    "reminders",
                    _ =>
                    {
                        runs.Enqueue(app);
                        return Task.CompletedTask;
                    },
                    new WaitChangingClock(
                        new GivenWallClock(() => time),
                        wait =>
                        {
                            if (wait == TimeSpan.FromMinutes(1) || wait == TimeSpan.FromHours(1))
                                nextWait.TrySetResult();
                            return Timeout.InfiniteTimeSpan;
                        }
                    )
                ).At(pattern, TimeZoneInfo.Utc)
                    .WithTurns(turns);
        using var first = new TestedApp(cycle("first", firstWait));
        using var second = new TestedApp(cycle("second", secondWait));
        await first.StartAsync();
        await firstWait.Task.WaitAsync(TimeSpan.FromSeconds(10));
        storageTime = time.AddSeconds(secondsApart);
        await second.StartAsync();
        await secondWait.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(["first"], runs);
    }
}
