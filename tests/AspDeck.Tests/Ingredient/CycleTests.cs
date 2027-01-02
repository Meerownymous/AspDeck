using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Clock;
using AspDeck.Tests.Logger;
using AspDeck.Tests.Rules;
using AspDeck.Tests.Turn;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using OneOf;
using Replycate;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class CycleTests
{
    [Fact]
    public async Task RunsBesideAnotherCycle()
    {
        var firstRun = new TaskCompletionSource<string>();
        var secondRun = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10)
                ).Doing(() => firstRun.TrySetResult("invitations")),
                new Cycle(
                    "sessions",
                    TimeSpan.FromMinutes(5)
                ).Doing(() => secondRun.TrySetResult("sessions"))
            );
        await app.StartAsync();

        Assert.Equal(
            ["invitations", "sessions"],
            await Task
                .WhenAll(firstRun.Task, secondRun.Task)
                .WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task PausesOnceWorkHasEnded()
    {
        var steps = new ConcurrentQueue<string>();
        var thirdPause = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10),
                    new WaitChangingClock(pause =>
                    {
                        steps.Enqueue($"{pause}");
                        if (steps.Count >= 6)
                            thirdPause.TrySetResult();
                        return TimeSpan.Zero;
                    })
                ).Doing(async _ =>
                {
                    steps.Enqueue("begin");
                    await Task.Delay(10);
                    steps.Enqueue("end");
                })
            );
        await app.StartAsync();
        await thirdPause.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            ["begin", "end", "00:10:00", "begin", "end", "00:10:00"],
            steps.Take(6)
        );
    }

    [Fact]
    public async Task RunsWorkThatTakesNoSignal()
    {
        var result = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10)
                ).Doing(async () =>
                {
                    await Task.Yield();
                    result.TrySetResult("removed");
                })
            );
        await app.StartAsync();

        Assert.Equal(
            "removed",
            await result.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task BeginsOnceAppHasStarted()
    {
        var beginning = new TaskCompletionSource();
        var begunAhead = false;
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10)
                ).Doing(() => beginning.TrySetResult()),
                new AsIngredient(builder =>
                    builder.Services.AddHostedService(_ =>
                        new GivenStart(async () =>
                        {
                            await Task.WhenAny(
                                beginning.Task,
                                Task.Delay(100)
                            );
                            begunAhead = beginning.Task.IsCompleted;
                        })
                    )
                )
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.False(begunAhead);
    }

    [Fact]
    public async Task DoesNoWorkIfAppFailsToStart()
    {
        var beginning = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10)
                ).Doing(() => beginning.TrySetResult()),
                new AsIngredient(builder =>
                    builder.Services.AddHostedService(_ =>
                        new GivenStart(async () =>
                        {
                            await Task.WhenAny(
                                beginning.Task,
                                Task.Delay(100)
                            );
                            throw new TimeoutException();
                        })
                    )
                )
            );
        await Record.ExceptionAsync(() => app.StartAsync());

        Assert.False(beginning.Task.IsCompleted);
    }

    [Fact]
    public async Task LetsAppStartWhileWorkBlocksThread()
    {
        var beginning = new TaskCompletionSource();
        using var gate = new ManualResetEventSlim();
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10)
                ).Doing(() =>
                {
                    beginning.TrySetResult();
                    gate.Wait();
                })
            );
        var appStart = Task.Run(() => app.StartAsync());
        await beginning.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var first =
            await Task.WhenAny(
                appStart,
                Task.Delay(TimeSpan.FromSeconds(10))
            );
        gate.Set();

        Assert.Same(appStart, first);
    }

    [Theory]
    [InlineData(false, "System.TimeoutException")]
    [InlineData(true, "System.OperationCanceledException")]
    public async Task LogsFailureAndRunsAgain(bool cancelled, string failure)
    {
        var messages = new ConcurrentQueue<string>();
        var runs = new ConcurrentQueue<string>();
        var secondRun = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new MessageNotingLogger(messages))
                    )
                ),
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10),
                    new WaitChangingClock(TimeSpan.Zero)
                ).Doing(_ =>
                {
                    runs.Enqueue("run");
                    if (runs.Count == 2)
                        secondRun.TrySetResult();
                    return
                        runs.Count == 1
                            ? throw (cancelled ? new OperationCanceledException() : new TimeoutException())
                            : Task.CompletedTask;
                })
            );
        await app.StartAsync();
        await secondRun.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.StartsWith(
            $"Error: A run of the cycle invitations failed. {failure}",
            Assert.Single(messages, message => message.StartsWith("Error"))
        );
    }

    [Fact]
    public async Task LogsNoErrorIfStopEndsRun()
    {
        var messages = new ConcurrentQueue<string>();
        var beginning = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new MessageNotingLogger(messages))
                    )
                ),
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10)
                ).Doing(cancel =>
                {
                    beginning.TrySetResult();
                    return Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                })
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await app.StopAsync();

        Assert.DoesNotContain(
            messages,
            message => message.StartsWith("Error")
        );
    }

    [Fact]
    public async Task SignalsStopToEachCycleAtOnce()
    {
        using var beginning = new CountdownEvent(2);
        using var stopSignal = new CountdownEvent(2);
        var work =
            (CancellationToken cancel) =>
            {
                beginning.Signal();
                cancel.WaitHandle.WaitOne();
                stopSignal.Signal();
                stopSignal.Wait();
                return Task.CompletedTask;
            };
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10)
                ).Doing(work),
                new Cycle(
                    "sessions",
                    TimeSpan.FromMinutes(5)
                ).Doing(work)
            );
        await app.StartAsync();
        beginning.Wait(TimeSpan.FromSeconds(10));
        await app
            .StopAsync()
            .WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(stopSignal.IsSet);
    }

    [Fact]
    public async Task SignalsStopIfAppIsDisposedAlone()
    {
        var beginning = new TaskCompletionSource();
        var stopSignal = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10)
                ).Doing(async cancel =>
                {
                    using var note = cancel.Register(() => stopSignal.TrySetResult("signalled"));
                    beginning.TrySetResult();
                    await stopSignal.Task;
                })
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(TimeSpan.FromSeconds(10));
        app.Dispose();

        Assert.Equal(
            "signalled",
            await stopSignal.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task WaitsForRunAtStop()
    {
        var beginning = new TaskCompletionSource();
        var ended = false;
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10)
                ).Doing(async () =>
                {
                    beginning.TrySetResult();
                    await Task.Delay(100);
                    ended = true;
                })
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await app.StopAsync();

        Assert.True(ended);
    }

    [Fact]
    public async Task WaitsAtStopForShutdownTimeAlone()
    {
        var beginning = new TaskCompletionSource();
        var gate = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new AsIngredient(builder =>
                    builder.Services.Configure<HostOptions>(options =>
                        options.ShutdownTimeout = TimeSpan.FromMilliseconds(100)
                    )
                ),
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10)
                ).Doing(() =>
                {
                    beginning.TrySetResult();
                    return gate.Task;
                })
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Null(
            await Record.ExceptionAsync(() =>
                app.StopAsync()
                    .WaitAsync(TimeSpan.FromSeconds(10))
            )
        );
    }

    [Fact]
    public async Task StopsInShutdownTimeThoughEndOfWorkBlocksThread()
    {
        var beginning = new TaskCompletionSource();
        using var gate = new ManualResetEventSlim();
        using var app =
            new TestedApp(
                new AsIngredient(builder =>
                    builder.Services.Configure<HostOptions>(options =>
                        options.ShutdownTimeout = TimeSpan.FromMilliseconds(100)
                    )
                ),
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10)
                ).Doing(async cancel =>
                {
                    beginning.TrySetResult();
                    await Record.ExceptionAsync(() =>
                        new TaskCompletionSource()
                            .Task
                            .WaitAsync(cancel)
                    );
                    gate.Wait();
                })
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var appStop = Task.Run(() => app.StopAsync());
        var first =
            await Task.WhenAny(
                appStop,
                Task.Delay(TimeSpan.FromSeconds(10))
            );
        gate.Set();

        Assert.Same(appStop, first);
    }

    [Fact]
    public async Task RunsAgainIfLogFails()
    {
        var runs = new ConcurrentQueue<string>();
        var secondRun = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new ErrorRefusingLogger())
                    )
                ),
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10),
                    new WaitChangingClock(TimeSpan.Zero)
                ).Doing(() =>
                {
                    runs.Enqueue("run");
                    if (runs.Count == 2)
                        secondRun.TrySetResult("second run");
                    throw new TimeoutException();
                })
            );
        await app.StartAsync();

        Assert.Equal(
            "second run",
            await secondRun.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task EndsPauseAtStop()
    {
        var firstPause = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10),
                    new WaitChangingClock(_ =>
                    {
                        firstPause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                ).Doing(_ => Task.CompletedTask)
            );
        await app.StartAsync();
        await firstPause.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Null(
            await Record.ExceptionAsync(() =>
                app.StopAsync()
                    .WaitAsync(TimeSpan.FromSeconds(10))
            )
        );
    }

    [Theory]
    [InlineData("00:00:00")]
    [InlineData("-00:10:00")]
    [InlineData("-00:00:00.0010000")]
    [InlineData("00:00:00.0009999")]
    [InlineData("49.00:00:00.0000001")]
    public async Task StopsStartWithUselessPause(string pause)
    {
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.Parse(pause)
                ).Doing(() => { })
            );

        Assert.Equal(
            $"The cycle invitations has a pause of {pause}. "
            + "It needs one between 1 millisecond and 49 days.",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())
            ).Message
        );
    }

    [Theory]
    [InlineData("00:00:00.0010000")]
    [InlineData("49.00:00:00")]
    public async Task PausesForShortestAndLongestTime(string pause)
    {
        var secondRun = new TaskCompletionSource<string>();
        var pauses = new ConcurrentQueue<string>();
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.Parse(pause),
                    new WaitChangingClock(wait =>
                    {
                        pauses.Enqueue($"{wait}");
                        return TimeSpan.Zero;
                    })
                ).Doing(_ =>
                {
                    foreach (var earlierPause in pauses)
                        secondRun.TrySetResult(earlierPause);
                    return Task.CompletedTask;
                })
            );
        await app.StartAsync();

        Assert.Equal(
            pause,
            await secondRun.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Theory]
    [InlineData("03:00", "2026-01-10T01:00:00Z", "2026-01-10T02:00:00Z")]
    [InlineData("03:00", "2026-01-10T02:00:00Z", "2026-01-10T02:00:00Z")]
    [InlineData("03:00", "2026-01-10T02:00:00.001Z", "2026-01-11T02:00:00Z")]
    [InlineData("03:00", "2026-01-10T23:30:00Z", "2026-01-11T02:00:00Z")]
    [InlineData("03:00", "2026-03-29T00:00:00Z", "2026-03-29T01:00:00Z")]
    [InlineData("02:30", "2026-03-28T22:00:00Z", "2026-03-29T01:30:00Z")]
    [InlineData("02:30", "2026-10-24T22:00:00Z", "2026-10-25T00:30:00Z")]
    [InlineData("02:30", "2026-10-25T00:45:00Z", "2026-10-25T01:30:00Z")]
    public async Task RunsFirstAtTimeOfDay(string time, string start, string firstRun)
    {
        var moment = new TaskCompletionSource<DateTimeOffset>();
        var clock =
            new JumpingClock(DateTimeOffset.Parse(start));
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    clock
                ).FirstRunAt(
                    TimeOnly.Parse(time),
                    TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin")
                ).Doing(_ =>
                {
                    moment.TrySetResult(clock.GetUtcNow());
                    return new TaskCompletionSource().Task;
                })
            );
        await app.StartAsync();

        Assert.Equal(
            DateTimeOffset.Parse(firstRun),
            await moment.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task RunsNeverAheadOfTimeOfDay()
    {
        var start = new DateTimeOffset(2026, 1, 10, 23, 0, 0, TimeSpan.Zero);
        var earliness = TimeSpan.FromMilliseconds(15);
        var moment = new TaskCompletionSource<DateTimeOffset>();
        var clock =
            new WaitChangingClock(
                new JumpingClock(start),
                wait => wait > earliness ? wait - earliness : wait
            );
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1),
                    clock
                ).FirstRunAt(TimeOnly.MinValue, TimeZoneInfo.Utc)
                    .Doing(_ =>
                    {
                        moment.TrySetResult(clock.GetUtcNow());
                        return new TaskCompletionSource().Task;
                    })
            );
        await app.StartAsync();

        Assert.Equal(
            start.AddHours(1),
            await moment.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task KeepsPauseBehindFirstRun()
    {
        var start = new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);
        var moments = new ConcurrentQueue<TimeSpan>();
        var thirdRun = new TaskCompletionSource();
        var clock = new JumpingClock(start);
        var delay = TimeSpan.FromMinutes(5);
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromHours(1),
                    clock
                ).FirstRunAfter(delay)
                    .Doing(_ =>
                    {
                        moments.Enqueue(clock.GetUtcNow() - start);
                        if (moments.Count == 3)
                            thirdRun.TrySetResult();
                        return Task.CompletedTask;
                    })
            );
        await app.StartAsync();
        await thirdRun.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            ["00:05:00", "01:05:00", "02:05:00"],
            moments
                .Take(3)
                .Select(moment => $"{moment}")
        );
    }

    [Theory]
    [InlineData("time last", "03:00:00")]
    [InlineData("delay last", "00:05:00")]
    [InlineData("constructor", "00:05:00")]
    [InlineData("other environment", "00:00:00")]
    public async Task TakesLastFirstRun(string form, string wait)
    {
        var start = new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);
        var moment = new TaskCompletionSource<string>();
        var clock = new JumpingClock(start);
        var delay = TimeSpan.FromMinutes(5);
        var pause = TimeSpan.FromDays(1);
        var work =
            (CancellationToken _) =>
            {
                moment.TrySetResult($"{clock.GetUtcNow() - start}");
                return new TaskCompletionSource().Task;
            };
        var cycle =
            new Cycle("reminders", pause, clock)
                .Doing(work);
        using var app =
            new TestedApp(
                form switch
                {
                    "time last" =>
                        cycle
                            .FirstRunAfter(delay)
                            .FirstRunAt(new TimeOnly(3, 0), TimeZoneInfo.Utc),
                    "delay last" =>
                        cycle
                            .FirstRunAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
                            .FirstRunAfter(delay),
                    "constructor" =>
                        new Cycle(
                            "reminders",
                            pause,
                            clock,
                            new FirstRunDelay(delay)
                        ).Doing(work),
                    _ =>
                        new Cycle(
                            cycle,
                            new FirstRunDelay(delay)
                                .In("Moon")
                        )
                }
            );
        await app.StartAsync();

        Assert.Equal(
            wait,
            await moment.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task EndsWaitForFirstRunAtStop()
    {
        var runs = new ConcurrentQueue<string>();
        var delay = TimeSpan.FromMinutes(5);
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1)
                ).FirstRunAfter(delay)
                    .Doing(() => runs.Enqueue("run"))
            );
        await app.StartAsync();
        await app.StopAsync()
            .WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Empty(runs);
    }

    [Theory]
    [InlineData("-00:00:01")]
    [InlineData("49.00:00:01")]
    public async Task StopsStartWithUselessFirstWait(string wait)
    {
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1)
                ).FirstRunAfter(TimeSpan.Parse(wait))
                    .Doing(() => { })
            );

        Assert.StartsWith(
            $"The first run of a cycle cannot wait for {wait}. ",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())
            ).Message
        );
    }

    [Theory]
    [InlineData("signal")]
    [InlineData("async signal")]
    [InlineData("method with signal")]
    [InlineData("task")]
    [InlineData("async task")]
    [InlineData("method with task")]
    [InlineData("action")]
    [InlineData("method without task")]
    [InlineData("value task")]
    [InlineData("method with value task")]
    public async Task TakesTurnForEachFormOfWork(string form)
    {
        var takes = new ConcurrentQueue<(string Name, TimeSpan Span, bool Ran)>();
        var secondTake = new TaskCompletionSource();
        using var run = new CancellationTokenSource();
        var day = TimeSpan.FromDays(1);
        var turns =
            new AsTurns((name, _, span, _) =>
            {
                takes.Enqueue((name, span, run.IsCancellationRequested));
                if (takes.Count == 2)
                    secondTake.TrySetResult();
                return Task.FromResult(true);
            });
        using var app =
            new TestedApp(
                form switch
                {
                    "signal" =>
                        new Cycle("reminders", day)
                            .WithTurns(turns)
                            .Doing(_ => run.CancelAsync()),
                    "async signal" =>
                        new Cycle("reminders", day)
                            .WithTurns(turns)
                            .Doing(async _ => await run.CancelAsync()),
                    "method with signal" =>
                        new Cycle("reminders", day)
                            .WithTurns(turns)
                            .Doing(new Func<CancellationToken, Task>(_ => run.CancelAsync()).Invoke),
                    "task" =>
                        new Cycle("reminders", day)
                            .WithTurns(turns)
                            .Doing(() => run.CancelAsync()),
                    "async task" =>
                        new Cycle("reminders", day)
                            .WithTurns(turns)
                            .Doing(async () => await run.CancelAsync()),
                    "method with task" =>
                        new Cycle("reminders", day)
                            .WithTurns(turns)
                            .Doing(run.CancelAsync),
                    "action" =>
                        new Cycle("reminders", day)
                            .WithTurns(turns)
                            .Doing(() => run.Cancel()),
                    "method without task" =>
                        new Cycle("reminders", day)
                            .WithTurns(turns)
                            .Doing(run.Cancel),
                    "value task" =>
                        new Cycle("reminders", day)
                            .WithTurns(turns)
                            .Doing(() => new ValueTask(run.CancelAsync())),
                    _ =>
                        new Cycle("reminders", day)
                            .WithTurns(turns)
                            .Doing(new Func<ValueTask>(() => new ValueTask(run.CancelAsync())).Invoke)
                }
            );
        await app.StartAsync();
        await secondTake.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            [("reminders", day, false), ("reminders", day, true)],
            takes.Take(2)
        );
    }

    [Theory]
    [InlineData("task")]
    [InlineData("task with result")]
    [InlineData("value task")]
    [InlineData("async value task")]
    [InlineData("async value task with result")]
    [InlineData("method with task")]
    [InlineData("method with value task")]
    [InlineData("value task and feature")]
    [InlineData("value task and turns")]
    [InlineData("async value task and turns")]
    public async Task WaitsAtStopForEachFormOfWork(string form)
    {
        var beginning = new TaskCompletionSource();
        var end = new TaskCompletionSource();
        var day = TimeSpan.FromDays(1);
        var turns = new RamTurns();
        var number =
            async () =>
            {
                beginning.TrySetResult();
                await Task.Delay(50);
                end.TrySetResult();
                return 1;
            };
        Func<Task> task = number;
        Func<ValueTask> valueTask = () => new ValueTask(number());
        Func<ValueTask<int>> valueTaskNumber = () => new ValueTask<int>(number());
        using var app =
            new TestedApp(
                form switch
                {
                    "task" =>
                        new Cycle("reminders", day)
                            .Doing(() => task()),
                    "task with result" =>
                        new Cycle("reminders", day)
                            .Doing(() => number()),
                    "value task" =>
                        new Cycle("reminders", day)
                            .Doing(() => valueTask()),
                    "async value task" =>
                        new Cycle("reminders", day)
                            .Doing(async () => await valueTask()),
                    "async value task with result" =>
                        new Cycle("reminders", day)
                            .Doing(async () => await valueTaskNumber()),
                    "method with task" =>
                        new Cycle("reminders", day)
                            .Doing(task.Invoke),
                    "method with value task" =>
                        new Cycle("reminders", day)
                            .Doing(valueTask.Invoke),
                    "value task and feature" =>
                        new Cycle(
                            "reminders",
                            day,
                            new FirstRunDelay(TimeSpan.Zero)
                        ).Doing(() => valueTask()),
                    "value task and turns" =>
                        new Cycle("reminders", day)
                            .WithTurns(turns)
                            .Doing(() => valueTask()),
                    _ =>
                        new Cycle("reminders", day)
                            .WithTurns(turns)
                            .Doing(async () => await valueTask())
                }
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await app.StopAsync();

        Assert.True(end.Task.IsCompleted);
    }

    [Theory]
    [InlineData("task")]
    [InlineData("async task")]
    [InlineData("method with task")]
    [InlineData("signal")]
    [InlineData("async signal")]
    [InlineData("method with signal")]
    [InlineData("value task")]
    [InlineData("result")]
    public async Task LogsRefusalOfEachFormOfWork(string form)
    {
        var failure = new TaskCompletionSource<string>();
        var day = TimeSpan.FromDays(1);
        OneOf<Done, Unavailable> outcome = new Unavailable("The printer is off.");
        var task = () => Task.FromResult(outcome);
        Func<Task<OneOf<Done, Unavailable>>> refuse = () => task();
        Func<CancellationToken, Task<OneOf<Done, Unavailable>>> refuseUntil = _ => task();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new ErrorNotingLogger(failure))
                    )
                ),
                form switch
                {
                    "task" =>
                        new Cycle("reminders", day)
                            .Doing(() => task()),
                    "async task" =>
                        new Cycle("reminders", day)
                            .Doing(async () => await task()),
                    "method with task" =>
                        new Cycle("reminders", day)
                            .Doing(refuse.Invoke),
                    "signal" =>
                        new Cycle("reminders", day)
                            .Doing(_ => task()),
                    "async signal" =>
                        new Cycle("reminders", day)
                            .Doing(async _ => await task()),
                    "method with signal" =>
                        new Cycle("reminders", day)
                            .Doing(refuseUntil.Invoke),
                    "value task" =>
                        new Cycle("reminders", day)
                            .Doing(() => new ValueTask<OneOf<Done, Unavailable>>(task())),
                    _ =>
                        new Cycle("reminders", day)
                            .Doing(() => outcome)
                }
            );
        await app.StartAsync();

        Assert.Contains(
            "The work refused: Unavailable { The printer is off. }",
            await failure.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task StopsStartWithoutWork()
    {
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1)
                )
            );

        Assert.Equal(
            "The cycle reminders has no work. Add .Doing(…).",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task StopsStartWithTwoWorks()
    {
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1)
                ).Doing(() => { })
                    .Doing(() => { })
            );

        Assert.Equal(
            "The cycle reminders has more than one work. Remove all but one.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("new Cycle(\"mails\", pause).Doing(cancel => smtp.PostUntil(\"ada\", cancel))", "CS0315")]
    [InlineData("new Cycle(\"mails\", pause).Doing(new Cleanup())", "CS1503")]
    public void CompilesNoWorkOfAnotherForm(string ingredient, string error) =>
        Assert.Contains(
            error,
            new CompilerErrors(new IngredientCode(ingredient))
        );
}
