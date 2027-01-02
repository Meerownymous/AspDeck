using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Retry;
using AspDeck.Testing;
using AspDeck.Tests.Clock;
using AspDeck.Tests.Job;
using AspDeck.Tests.Logger;
using AspDeck.Tests.Rules;
using AspDeck.Tests.Turn;
using OneOf;
using Replycate;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class JobsTests
{
    [Fact]
    public async Task DoesJobAgainThatStopCutOff()
    {
        var beginning = new TaskCompletionSource();
        var secondRun = new TaskCompletionSource<Mail>();
        var mails = new RamBacklog<Mail>(new Mail("ada"));
        using var first =
            new TestedApp(
                new Jobs<Mail>("mails", mails)
                    .Doing((_, cancel) =>
                    {
                        beginning.TrySetResult();
                        return Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                    })
            );
        using var second =
            new TestedApp(
                new Jobs<Mail>("mails", mails)
                    .Doing((mail, _) =>
                    {
                        secondRun.TrySetResult(mail);
                        return Task.CompletedTask;
                    })
            );
        await first.StartAsync();
        await beginning.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await first.StopAsync();
        await second.StartAsync();

        Assert.Equal(
            new Mail("ada"),
            await secondRun.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task CountsNoTryIfStopMakesWorkThrow()
    {
        var beginning = new TaskCompletionSource();
        var lastTry = new DueJob<Mail>(new Mail("ada"), 9);
        var failedMails = new ConcurrentQueue<Mail>();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new AsBacklog<Mail>(
                        _ => Task.FromResult<IReadOnlyList<DueJob<Mail>>>([lastTry]),
                        (_, _) => Task.CompletedTask,
                        (_, _, _, _) => Task.CompletedTask,
                        (mail, _) =>
                        {
                            failedMails.Enqueue(mail);
                            return Task.CompletedTask;
                        }
                    )
                ).Doing(async (_, cancel) =>
                {
                    beginning.TrySetResult();
                    await Task
                        .Delay(Timeout.InfiniteTimeSpan, cancel)
                        .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                    throw new IOException();
                })
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await app.StopAsync();

        Assert.Empty(failedMails);
    }

    [Fact]
    public async Task DoesAllJobsOfListThatShrinks()
    {
        var sent = new ConcurrentQueue<string>();
        var pause = new TaskCompletionSource();
        var waiting =
            new List<DueJob<Mail>>
            {
                new(new Mail("ada"), 0),
                new(new Mail("dev"), 0)
            };
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new AsBacklog<Mail>(
                        _ => Task.FromResult<IReadOnlyList<DueJob<Mail>>>(waiting),
                        (mail, _) =>
                        {
                            waiting.RemoveAll(job => job.Job == mail);
                            return Task.CompletedTask;
                        },
                        (_, _, _, _) => Task.CompletedTask,
                        (_, _) => Task.CompletedTask
                    ),
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        pause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                ).Doing((mail, _) =>
                {
                    sent.Enqueue(mail.To);
                    return Task.CompletedTask;
                })
            );
        await app.StartAsync();
        await pause.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(["ada", "dev"], sent);
    }

    [Fact]
    public async Task DoesDoneJobNeverAgain()
    {
        var runs = new ConcurrentQueue<string>();
        var firstPause = new TaskCompletionSource();
        var secondPause = new TaskCompletionSource();
        var mails = new RamBacklog<Mail>(new Mail("ada"));
        using var first =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    mails,
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        firstPause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                ).Doing((_, _) =>
                {
                    runs.Enqueue("first");
                    return Task.CompletedTask;
                })
            );
        using var second =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    mails,
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        secondPause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                ).Doing((_, _) =>
                {
                    runs.Enqueue("second");
                    return Task.CompletedTask;
                })
            );
        await first.StartAsync();
        await firstPause.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await first.StopAsync();
        await second.StartAsync();
        await secondPause.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(["first"], runs);
    }

    [Fact]
    public async Task EndsJobWhoseWorkIsDoneDuringStop()
    {
        var beginning = new TaskCompletionSource();
        var mails =
            new RamBacklog<Mail>(
                new Mail("ada"),
                new Mail("dev")
            );
        using var app =
            new TestedApp(
                new Jobs<Mail>("mails", mails)
                    .Doing(async (_, cancel) =>
                    {
                        beginning.TrySetResult();
                        await Task
                            .Delay(Timeout.InfiniteTimeSpan, cancel)
                            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                    })
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await app.StopAsync();

        Assert.Equal(
            new Mail("dev"),
            Assert
                .Single(await mails.DueJobs())
                .Job
        );
    }

    [Fact]
    public async Task DoesJobsOneAfterAnother()
    {
        var steps = new ConcurrentQueue<string>();
        var pause = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new RamBacklog<Mail>(
                        new Mail("ada"),
                        new Mail("dev")
                    ),
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        pause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                ).Doing(async (mail, _) =>
                {
                    steps.Enqueue($"begin {mail.To}");
                    await Task.Yield();
                    steps.Enqueue($"end {mail.To}");
                })
            );
        await app.StartAsync();
        await pause.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(["begin ada", "end ada", "begin dev", "end dev"], steps);
    }

    [Fact]
    public async Task WorksBesideJobsOfAnotherKind()
    {
        using var meeting = new CountdownEvent(2);
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new RamBacklog<Mail>(new Mail("ada"))
                ).Doing((_, _) =>
                {
                    meeting.Signal();
                    meeting.Wait(TimeSpan.FromSeconds(10));
                    return Task.CompletedTask;
                }),
                new Jobs<Guid>(
                    "invoices",
                    new RamBacklog<Guid>(Guid.NewGuid())
                ).Doing((_, _) =>
                {
                    meeting.Signal();
                    meeting.Wait(TimeSpan.FromSeconds(10));
                    return Task.CompletedTask;
                })
            );
        await app.StartAsync();

        Assert.True(
            meeting.Wait(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task DoesWorkThatTakesNoSignal()
    {
        var sent = new TaskCompletionSource<Mail>();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new RamBacklog<Mail>(new Mail("ada"))
                ).Doing(async mail =>
                {
                    await Task.Yield();
                    sent.TrySetResult(mail);
                })
            );
        await app.StartAsync();

        Assert.Equal(
            new Mail("ada"),
            await sent.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task TriesFailedJobAgainBehindOthers()
    {
        var start = new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);
        var clock = new JumpingClock(start);
        var runs = new ConcurrentQueue<string>();
        var lastRun = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new RamBacklog<Mail>(
                        clock,
                        new Mail("ada"),
                        new Mail("dev")
                    ),
                    TimeSpan.FromSeconds(5),
                    clock
                ).Doing((mail, _) =>
                {
                    runs.Enqueue($"{mail.To} {clock.GetUtcNow() - start}");
                    if (runs.Count == 3)
                        lastRun.TrySetResult();
                    return
                        runs.Count == 1
                            ? throw new TimeoutException()
                            : Task.CompletedTask;
                })
            );
        await app.StartAsync();
        await lastRun.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(["ada 00:00:00", "dev 00:00:00", "ada 00:01:00"], runs);
    }

    [Fact]
    public async Task LogsErrorAtFourteenthAndLastTry()
    {
        var messages = new ConcurrentQueue<string>();
        var clock = new JumpingClock(DateTimeOffset.UnixEpoch);
        var failure = new TaskCompletionSource();
        var jobs =
            new RamBacklog<Mail>(
                clock,
                new Mail("ada")
            );
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new MessageNotingLogger(messages))
                    )
                ),
                new Jobs<Mail>(
                    "mails",
                    new AsBacklog<Mail>(
                        jobs.DueJobs,
                        jobs.End,
                        jobs.Postpone,
                        async (job, cancel) =>
                        {
                            await jobs.Fail(job, cancel);
                            failure.TrySetResult();
                        }
                    ),
                    TimeSpan.FromMinutes(1),
                    clock
                ).Doing(_ => throw new TimeoutException())
            );
        await app.StartAsync();
        await failure.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            [
                .. new GrowingPauses()
                    .Select((pause, index) =>
                        $"Warning: One of the jobs mails failed at try {index + 1}. "
                        + $"The next one comes after {pause}. System.TimeoutException"
                    ),
                "Error: One of the jobs mails failed at try 14, its last one. System.TimeoutException"
            ],
            messages
                .Where(message => message.Contains("jobs mails"))
                .Select(message => message.Split(": The operation")[0])
        );
    }

    [Fact]
    public async Task PausesWhileStorageIsDown()
    {
        var steps = new ConcurrentQueue<string>();
        var sent = new TaskCompletionSource();
        var backlog = new RamBacklog<Mail>(new Mail("ada"));
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new AsBacklog<Mail>(
                        backlog,
                        cancel =>
                        {
                            steps.Enqueue("ask");
                            return
                                steps.Count < 4
                                    ? throw new TimeoutException()
                                    : backlog.DueJobs(cancel);
                        }
                    ),
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                    {
                        steps.Enqueue($"{wait}");
                        return TimeSpan.Zero;
                    })
                ).Doing((_, _) =>
                {
                    steps.Enqueue("work");
                    sent.TrySetResult();
                    return new TaskCompletionSource().Task;
                })
            );
        await app.StartAsync();
        await sent.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(["ask", "00:00:05", "ask", "00:00:05", "ask", "work"], steps);
    }

    [Fact]
    public async Task LogsThatStorageIsDown()
    {
        var messages = new ConcurrentQueue<string>();
        var pause = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new MessageNotingLogger(messages))
                    )
                ),
                new Jobs<Mail>(
                    "mails",
                    new AsBacklog<Mail>(
                        new RamBacklog<Mail>(),
                        _ => throw new TimeoutException()
                    ),
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        pause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                ).Doing((_, _) => Task.CompletedTask)
            );
        await app.StartAsync();
        await pause.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.StartsWith(
            "Error: The work on the jobs mails could not ask for due jobs. System.TimeoutException",
            Assert.Single(messages, message => message.StartsWith("Error"))
        );
    }

    [Fact]
    public async Task NotesEndAgainWithoutSecondRun()
    {
        var steps = new ConcurrentQueue<string>();
        var end = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new AsBacklog<Mail>(
                        new RamBacklog<Mail>(
                            new Mail("ada"),
                            new Mail("dev")
                        ),
                        (mail, _) =>
                        {
                            steps.Enqueue($"note {mail.To}");
                            if (mail.To == "dev")
                                end.TrySetResult();
                            return
                                steps.Count < 4
                                    ? throw new TimeoutException()
                                    : Task.CompletedTask;
                        }
                    ),
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                    {
                        steps.Enqueue($"{wait}");
                        return TimeSpan.Zero;
                    })
                ).Doing((mail, _) =>
                {
                    steps.Enqueue($"send {mail.To}");
                    return Task.CompletedTask;
                })
            );
        await app.StartAsync();
        await end.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            ["send ada", "note ada", "00:00:05", "note ada", "send dev", "note dev"],
            steps.Take(6)
        );
    }

    [Fact]
    public async Task NotesEndOnceMoreAtStop()
    {
        var notes = new ConcurrentQueue<Mail>();
        var pause = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new AsBacklog<Mail>(
                        new RamBacklog<Mail>(new Mail("ada")),
                        (mail, _) =>
                        {
                            notes.Enqueue(mail);
                            throw new TimeoutException();
                        }
                    ),
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        pause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                ).Doing((_, _) => Task.CompletedTask)
            );
        await app.StartAsync();
        await pause.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await app.StopAsync();

        Assert.Equal(2, notes.Count);
    }

    [Fact]
    public async Task GoesOnIfLogFails()
    {
        var sent = new TaskCompletionSource<Mail>();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new ErrorRefusingLogger())
                    )
                ),
                new Jobs<Mail>(
                    "mails",
                    new AsBacklog<Mail>(
                        _ =>
                            Task.FromResult<IReadOnlyList<DueJob<Mail>>>(
                                [
                                    new(new Mail("ada"), 9),
                                    new(new Mail("dev"), 0)
                                ]
                            ),
                        (_, _) => Task.CompletedTask,
                        (_, _, _, _) => Task.CompletedTask,
                        (_, _) => Task.CompletedTask
                    )
                ).Doing((mail, _) =>
                {
                    if (mail.To == "ada")
                        throw new TimeoutException();
                    sent.TrySetResult(mail);
                    return new TaskCompletionSource().Task;
                })
            );
        await app.StartAsync();

        Assert.Equal(
            new Mail("dev"),
            await sent.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task StopsStartWithUselessPause()
    {
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new RamBacklog<Mail>(),
                    TimeSpan.Zero
                ).Doing((_, _) => Task.CompletedTask)
            );

        Assert.Equal(
            "The work on the jobs mails has a pause of 00:00:00. It needs one between 1 millisecond and 49 days.",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())
            ).Message
        );
    }

    [Theory]
    [InlineData("signal")]
    [InlineData("async signal")]
    [InlineData("method with signal")]
    [InlineData("signal and pause")]
    [InlineData("method with pause")]
    [InlineData("task")]
    [InlineData("async task")]
    [InlineData("method with task")]
    [InlineData("value task")]
    [InlineData("method with value task")]
    [InlineData("action")]
    [InlineData("method without task")]
    public async Task TakesTurnForEachFormOfWork(string form)
    {
        var takes = new ConcurrentQueue<(string Name, TimeSpan Span, bool Ran)>();
        var secondTake = new TaskCompletionSource();
        using var run = new CancellationTokenSource();
        var pause = TimeSpan.FromSeconds(1);
        var mails = new RamBacklog<Mail>(new Mail("ada"));
        var work = new AsBacklog<Mail>(mails, (_, _) => run.CancelAsync());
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
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing((_, _) => run.CancelAsync()),
                    "async signal" =>
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing(async (_, _) => await run.CancelAsync()),
                    "method with signal" =>
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing(work.End),
                    "signal and pause" =>
                        new Jobs<Mail>("mails", mails, pause)
                            .WithTurns(turns)
                            .Doing((_, _) => run.CancelAsync()),
                    "method with pause" =>
                        new Jobs<Mail>("mails", mails, pause)
                            .WithTurns(turns)
                            .Doing(work.End),
                    "task" =>
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing(_ => run.CancelAsync()),
                    "async task" =>
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing(async _ => await run.CancelAsync()),
                    "method with task" =>
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing(new Func<Mail, Task>(_ => run.CancelAsync()).Invoke),
                    "value task" =>
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing(_ => new ValueTask(run.CancelAsync())),
                    "method with value task" =>
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing(new Func<Mail, ValueTask>(_ => new ValueTask(run.CancelAsync())).Invoke),
                    "action" =>
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing(_ => run.Cancel()),
                    _ =>
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing(new Action<Mail>(_ => run.Cancel()).Invoke)
                }
            );
        await app.StartAsync();
        await secondTake.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            [
                ("jobs mails", TimeSpan.FromMinutes(1), false),
                ("jobs mails", TimeSpan.Zero, true)
            ],
            takes.Take(2)
        );
    }

    [Theory]
    [InlineData("task")]
    [InlineData("task with result")]
    [InlineData("value task")]
    [InlineData("async task")]
    [InlineData("async value task")]
    [InlineData("async value task with result")]
    [InlineData("method with task")]
    [InlineData("method with task with result")]
    [InlineData("method with value task")]
    [InlineData("action")]
    [InlineData("action with result")]
    [InlineData("action in block")]
    [InlineData("method without task")]
    [InlineData("value task and feature")]
    [InlineData("async value task and feature")]
    [InlineData("action and feature")]
    [InlineData("value task and turns")]
    [InlineData("async value task and turns")]
    [InlineData("action and turns")]
    public async Task EndsJobOnceEachFormOfWorkIsDone(string form)
    {
        var steps = new ConcurrentQueue<string>();
        var end = new TaskCompletionSource();
        var turns = new RamTurns();
        var retries = new Retries(new SingleTry());
        var mails =
            new AsBacklog<Mail>(
                new RamBacklog<Mail>(new Mail("ada")),
                (_, _) =>
                {
                    steps.Enqueue("end");
                    end.TrySetResult();
                    return Task.CompletedTask;
                }
            );
        var number =
            async (Mail _) =>
            {
                await Task.Delay(50);
                steps.Enqueue("sent");
                return 1;
            };
        Func<Mail, Task> task = number;
        Func<Mail, ValueTask> valueTask = mail =>
            new ValueTask(number(mail));
        Func<Mail, ValueTask<int>> valueTaskNumber = mail =>
            new ValueTask<int>(number(mail));
        Action<Mail> action = _ => steps.Enqueue("sent");
        Func<Mail, int> count =
            _ =>
            {
                steps.Enqueue("sent");
                return 1;
            };
        using var app =
            new TestedApp(
                form switch
                {
                    "task" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(mail => task(mail)),
                    "task with result" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(mail => number(mail)),
                    "value task" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(mail => valueTask(mail)),
                    "async task" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(async mail => await task(mail)),
                    "async value task" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(async mail => await valueTask(mail)),
                    "async value task with result" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(async mail => await valueTaskNumber(mail)),
                    "method with task" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(task.Invoke),
                    "method with task with result" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(number.Invoke),
                    "method with value task" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(valueTask.Invoke),
                    "action" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(mail => action(mail)),
                    "action with result" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(mail => count(mail)),
                    "action in block" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(mail => { action(mail); }),
                    "method without task" =>
                        new Jobs<Mail>("mails", mails)
                            .Doing(action.Invoke),
                    "value task and feature" =>
                        new Jobs<Mail>("mails", mails, retries)
                            .Doing(mail => valueTask(mail)),
                    "async value task and feature" =>
                        new Jobs<Mail>("mails", mails, retries)
                            .Doing(async mail => await valueTask(mail)),
                    "action and feature" =>
                        new Jobs<Mail>("mails", mails, retries)
                            .Doing(mail => action(mail)),
                    "value task and turns" =>
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing(mail => valueTask(mail)),
                    "async value task and turns" =>
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing(async mail => await valueTask(mail)),
                    _ =>
                        new Jobs<Mail>("mails", mails)
                            .WithTurns(turns)
                            .Doing(mail => action(mail))
                }
            );
        await app.StartAsync();
        await end.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            ["sent", "end"],
            steps.Take(2)
        );
    }

    [Fact]
    public async Task HasGivenPauseBesideTurns()
    {
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new RamBacklog<Mail>(),
                    TimeSpan.Zero
                ).WithTurns(new RamTurns())
                    .Doing((_, _) => Task.CompletedTask)
            );

        Assert.Equal(
            "The work on the jobs mails has a pause of 00:00:00. It needs one between 1 millisecond and 49 days.",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())
            ).Message
        );
    }

    [Fact]
    public async Task SendsRemainingMailsOfCycleAfterRestart()
    {
        var customers = new ConcurrentDictionary<string, DateOnly>();
        var waiting = new ConcurrentQueue<Mail>();
        var sent = new ConcurrentQueue<string>();
        var cutOff = new TaskCompletionSource();
        var secondRun = new TaskCompletionSource();
        var allSent = new TaskCompletionSource();
        var pause = TimeSpan.FromMilliseconds(10);
        var mails =
            new AsBacklog<Mail>(
                _ =>
                {
                    if (secondRun.Task.IsCompleted && waiting.IsEmpty)
                        allSent.TrySetResult();
                    return Task.FromResult<IReadOnlyList<DueJob<Mail>>>(
                        waiting
                            .Select(mail => new DueJob<Mail>(mail, 0))
                            .ToArray()
                    );
                },
                (_, _) =>
                {
                    waiting.TryDequeue(out var _);
                    return Task.CompletedTask;
                },
                (_, _, _, _) => Task.CompletedTask,
                (_, _) => Task.CompletedTask
            );
        var addMissing =
            () =>
            {
                foreach (var customer in new[] { "ada", "dev" })
                    if (customers.TryAdd(customer, new DateOnly(2026, 12, 30)))
                        waiting.Enqueue(new Mail(customer));
            };
        using var first =
            new TestedApp(
                new Cycle(
                    "tea of the day",
                    TimeSpan.FromMinutes(10)
                ).Doing(() => addMissing()),
                new Jobs<Mail>("mails", mails, pause)
                    .Doing(async (mail, cancel) =>
                    {
                        if (mail.To == "dev")
                        {
                            cutOff.TrySetResult();
                            await Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                        }
                        sent.Enqueue(mail.To);
                    })
            );
        using var second =
            new TestedApp(
                new Cycle(
                    "tea of the day",
                    TimeSpan.FromMinutes(10)
                ).Doing(() =>
                {
                    addMissing();
                    secondRun.TrySetResult();
                }),
                new Jobs<Mail>("mails", mails, pause)
                    .Doing(async (mail, cancel) =>
                    {
                        await secondRun.Task.WaitAsync(cancel);
                        sent.Enqueue(mail.To);
                    })
            );
        await first.StartAsync();
        await cutOff.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await first.StopAsync();
        await second.StartAsync();
        await allSent.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(["ada", "dev"], sent);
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
    public async Task FailsWithRefusalOfEachFormOfWork(string form)
    {
        var end = new TaskCompletionSource<string>();
        var mails =
            new OutcomeNotingBacklog<string>(
                new DueJob<string>("ada", 0),
                end
            );
        OneOf<Done, Unavailable> outcome = new Unavailable("The printer is off.");
        var task = () => Task.FromResult(outcome);
        Func<string, Task<OneOf<Done, Unavailable>>> refuse = _ => task();
        Func<string, CancellationToken, Task<OneOf<Done, Unavailable>>> refuseUntil = (_, _) => task();
        using var app =
            new TestedApp(
                form switch
                {
                    "task" =>
                        new Jobs<string>("mails", mails)
                            .Doing(_ => task()),
                    "async task" =>
                        new Jobs<string>("mails", mails)
                            .Doing(async _ => await task()),
                    "method with task" =>
                        new Jobs<string>("mails", mails)
                            .Doing(refuse.Invoke),
                    "signal" =>
                        new Jobs<string>("mails", mails)
                            .Doing((_, _) => task()),
                    "async signal" =>
                        new Jobs<string>("mails", mails)
                            .Doing(async (_, _) => await task()),
                    "method with signal" =>
                        new Jobs<string>("mails", mails)
                            .Doing(refuseUntil.Invoke),
                    "value task" =>
                        new Jobs<string>("mails", mails)
                            .Doing(_ => new ValueTask<OneOf<Done, Unavailable>>(task())),
                    _ =>
                        new Jobs<string>("mails", mails)
                            .Doing(_ => outcome)
                }
            );
        await app.StartAsync();

        Assert.Equal(
            "1 failed, next after 00:01:00",
            await end.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task StopsStartWithoutWork()
    {
        using var app = new TestedApp(new Jobs<string>("mails", new RamBacklog<string>()));

        Assert.Equal(
            "The jobs mails have no work. Add .Doing(…).",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task StopsStartWithTwoWorks()
    {
        using var app =
            new TestedApp(
                new Jobs<string>("mails", new RamBacklog<string>())
                    .Doing(_ => { })
                    .Doing(_ => { })
            );

        Assert.Equal(
            "The jobs mails have more than one work. Remove all but one.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(smtp.PostUntil)", "CS0315")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing((mail, cancel) => smtp.PostUntil(mail, cancel))", "CS0315")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing((mail, cancel) => smtp.Print(mail))", "CS1929")]
    [InlineData("new Jobs<string>(\"mails\", mails).Doing(new MailCleanup())", "CS1929")]
    public void CompilesNoWorkOfAnotherForm(string ingredient, string error) =>
        Assert.Contains(
            error,
            new CompilerErrors(new IngredientCode(ingredient))
        );
}
