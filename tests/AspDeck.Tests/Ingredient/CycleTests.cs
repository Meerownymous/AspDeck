using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Clock;
using AspDeck.Tests.Logger;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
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
                    TimeSpan.FromMinutes(10),
                    () => firstRun.TrySetResult("invitations")
                ),
                new Cycle(
                    "sessions",
                    TimeSpan.FromMinutes(5),
                    () => secondRun.TrySetResult("sessions")
                )
            );
        await app.StartAsync();

        Assert.Equal(
            ["invitations", "sessions"],
            await Task
                .WhenAll(firstRun.Task, secondRun.Task)
                .WaitAsync(
                    TimeSpan.FromSeconds(10)
                )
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
                    async _ =>
                    {
                        steps.Enqueue("begin");
                        await Task.Delay(10);
                        steps.Enqueue("end");
                    },
                    new WaitChangingClock(pause =>
                    {
                        steps.Enqueue($"{pause}");
                        if (steps.Count >= 6)
                            thirdPause.TrySetResult();
                        return TimeSpan.Zero;
                    })
                )
            );
        await app.StartAsync();
        await thirdPause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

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
                    TimeSpan.FromMinutes(10),
                    async () =>
                    {
                        await Task.Yield();
                        result.TrySetResult("removed");
                    }
                )
            );
        await app.StartAsync();

        Assert.Equal(
            "removed",
            await result.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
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
                    TimeSpan.FromMinutes(10),
                    () => beginning.TrySetResult()
                ),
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
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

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
                    TimeSpan.FromMinutes(10),
                    () => beginning.TrySetResult()
                ),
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
                    TimeSpan.FromMinutes(10),
                    () =>
                    {
                        beginning.TrySetResult();
                        gate.Wait();
                    }
                )
            );
        var appStart = Task.Run(() => app.StartAsync());
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        var first =
            await Task.WhenAny(
                appStart,
                Task.Delay(
                    TimeSpan.FromSeconds(10)
                )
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
                        new GivenLoggerProvider(
                            new MessageNotingLogger(messages)
                        )
                    )
                ),
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10),
                    _ =>
                    {
                        runs.Enqueue("run");
                        if (runs.Count == 2)
                            secondRun.TrySetResult();
                        return
                            runs.Count == 1
                                ? throw (cancelled ? new OperationCanceledException() : new TimeoutException())
                                : Task.CompletedTask;
                    },
                    new WaitChangingClock(TimeSpan.Zero)
                )
            );
        await app.StartAsync();
        await secondRun.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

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
                        new GivenLoggerProvider(
                            new MessageNotingLogger(messages)
                        )
                    )
                ),
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10),
                    cancel =>
                    {
                        beginning.TrySetResult();
                        return Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                    }
                )
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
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
                    TimeSpan.FromMinutes(10),
                    work
                ),
                new Cycle(
                    "sessions",
                    TimeSpan.FromMinutes(5),
                    work
                )
            );
        await app.StartAsync();
        beginning.Wait(
            TimeSpan.FromSeconds(10)
        );
        await app
            .StopAsync()
            .WaitAsync(
                TimeSpan.FromSeconds(10)
            );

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
                    TimeSpan.FromMinutes(10),
                    async cancel =>
                    {
                        using var note = cancel.Register(() => stopSignal.TrySetResult("signalled"));
                        beginning.TrySetResult();
                        await stopSignal.Task;
                    }
                )
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        app.Dispose();

        Assert.Equal(
            "signalled",
            await stopSignal.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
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
                    TimeSpan.FromMinutes(10),
                    async () =>
                    {
                        beginning.TrySetResult();
                        await Task.Delay(100);
                        ended = true;
                    }
                )
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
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
                    TimeSpan.FromMinutes(10),
                    () =>
                    {
                        beginning.TrySetResult();
                        return gate.Task;
                    }
                )
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Null(
            await Record.ExceptionAsync(() =>
                app.StopAsync()
                    .WaitAsync(
                        TimeSpan.FromSeconds(10)
                    )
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
                    TimeSpan.FromMinutes(10),
                    async cancel =>
                    {
                        beginning.TrySetResult();
                        await Record.ExceptionAsync(() =>
                            new TaskCompletionSource()
                                .Task
                                .WaitAsync(cancel)
                        );
                        gate.Wait();
                    }
                )
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        var appStop = Task.Run(() => app.StopAsync());
        var first =
            await Task.WhenAny(
                appStop,
                Task.Delay(
                    TimeSpan.FromSeconds(10)
                )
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
                    _ =>
                    {
                        runs.Enqueue("run");
                        if (runs.Count == 2)
                            secondRun.TrySetResult("second run");
                        throw new TimeoutException();
                    },
                    new WaitChangingClock(TimeSpan.Zero)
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
    public async Task EndsPauseAtStop()
    {
        var firstPause = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Cycle(
                    "invitations",
                    TimeSpan.FromMinutes(10),
                    _ => Task.CompletedTask,
                    new WaitChangingClock(_ =>
                    {
                        firstPause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                )
            );
        await app.StartAsync();
        await firstPause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Null(
            await Record.ExceptionAsync(() =>
                app.StopAsync()
                    .WaitAsync(
                        TimeSpan.FromSeconds(10)
                    )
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
                    TimeSpan.Parse(pause),
                    () => { }
                )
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
                    _ =>
                    {
                        foreach (var earlierPause in pauses)
                            secondRun.TrySetResult(earlierPause);
                        return Task.CompletedTask;
                    },
                    new WaitChangingClock(wait =>
                    {
                        pauses.Enqueue($"{wait}");
                        return TimeSpan.Zero;
                    })
                )
            );
        await app.StartAsync();

        Assert.Equal(
            pause,
            await secondRun.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }
}
