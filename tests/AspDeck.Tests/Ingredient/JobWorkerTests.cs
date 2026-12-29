using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Retry;
using AspDeck.Testing;
using AspDeck.Tests.Clock;
using AspDeck.Tests.Job;
using AspDeck.Tests.Logger;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class JobWorkerTests
{
    [Fact]
    public async Task DoesJobAgainThatStopCutOff()
    {
        var beginning = new TaskCompletionSource();
        var secondRun = new TaskCompletionSource<Mail>();
        var mails = new RamJobs<Mail>(new Mail("ada"));
        using var first =
            new TestedApp(
                new JobWorker<Mail>(
                    "mails",
                    mails,
                    (_, cancel) =>
                    {
                        beginning.TrySetResult();
                        return Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                    }
                )
            );
        using var second =
            new TestedApp(
                new JobWorker<Mail>(
                    "mails",
                    mails,
                    (mail, _) =>
                    {
                        secondRun.TrySetResult(mail);
                        return Task.CompletedTask;
                    }
                )
            );
        await first.StartAsync();
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        await first.StopAsync();
        await second.StartAsync();

        Assert.Equal(
            new Mail("ada"),
            await secondRun.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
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
                new JobWorker<Mail>(
                    "mails",
                    new AsJobs<Mail>(
                        _ => Task.FromResult<IReadOnlyList<DueJob<Mail>>>([lastTry]),
                        (_, _) => Task.CompletedTask,
                        (_, _, _, _) => Task.CompletedTask,
                        (mail, _) =>
                        {
                            failedMails.Enqueue(mail);
                            return Task.CompletedTask;
                        }
                    ),
                    async (_, cancel) =>
                    {
                        beginning.TrySetResult();
                        await Task
                            .Delay(Timeout.InfiniteTimeSpan, cancel)
                            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                        throw new IOException();
                    }
                )
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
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
                new JobWorker<Mail>(
                    "mails",
                    new AsJobs<Mail>(
                        _ => Task.FromResult<IReadOnlyList<DueJob<Mail>>>(waiting),
                        (mail, _) =>
                        {
                            waiting.RemoveAll(job => job.Job == mail);
                            return Task.CompletedTask;
                        },
                        (_, _, _, _) => Task.CompletedTask,
                        (_, _) => Task.CompletedTask
                    ),
                    (mail, _) =>
                    {
                        sent.Enqueue(mail.To);
                        return Task.CompletedTask;
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        pause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                )
            );
        await app.StartAsync();
        await pause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(["ada", "dev"], sent);
    }

    [Fact]
    public async Task DoesDoneJobNeverAgain()
    {
        var runs = new ConcurrentQueue<string>();
        var firstPause = new TaskCompletionSource();
        var secondPause = new TaskCompletionSource();
        var mails = new RamJobs<Mail>(new Mail("ada"));
        using var first =
            new TestedApp(
                new JobWorker<Mail>(
                    "mails",
                    mails,
                    (_, _) =>
                    {
                        runs.Enqueue("first");
                        return Task.CompletedTask;
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        firstPause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                )
            );
        using var second =
            new TestedApp(
                new JobWorker<Mail>(
                    "mails",
                    mails,
                    (_, _) =>
                    {
                        runs.Enqueue("second");
                        return Task.CompletedTask;
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        secondPause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                )
            );
        await first.StartAsync();
        await firstPause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        await first.StopAsync();
        await second.StartAsync();
        await secondPause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(["first"], runs);
    }

    [Fact]
    public async Task EndsJobWhoseWorkIsDoneDuringStop()
    {
        var beginning = new TaskCompletionSource();
        var mails =
            new RamJobs<Mail>(
                new Mail("ada"),
                new Mail("dev")
            );
        using var app =
            new TestedApp(
                new JobWorker<Mail>(
                    "mails",
                    mails,
                    async (_, cancel) =>
                    {
                        beginning.TrySetResult();
                        await Task
                            .Delay(Timeout.InfiniteTimeSpan, cancel)
                            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                    }
                )
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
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
                new JobWorker<Mail>(
                    "mails",
                    new RamJobs<Mail>(
                        new Mail("ada"),
                        new Mail("dev")
                    ),
                    async (mail, _) =>
                    {
                        steps.Enqueue($"begin {mail.To}");
                        await Task.Yield();
                        steps.Enqueue($"end {mail.To}");
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        pause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                )
            );
        await app.StartAsync();
        await pause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(["begin ada", "end ada", "begin dev", "end dev"], steps);
    }

    [Fact]
    public async Task WorksBesideWorkerOfAnotherKind()
    {
        using var meeting = new CountdownEvent(2);
        using var app =
            new TestedApp(
                new JobWorker<Mail>(
                    "mails",
                    new RamJobs<Mail>(new Mail("ada")),
                    (_, _) =>
                    {
                        meeting.Signal();
                        meeting.Wait(
                            TimeSpan.FromSeconds(10)
                        );
                        return Task.CompletedTask;
                    }
                ),
                new JobWorker<Guid>(
                    "invoices",
                    new RamJobs<Guid>(Guid.NewGuid()),
                    (_, _) =>
                    {
                        meeting.Signal();
                        meeting.Wait(
                            TimeSpan.FromSeconds(10)
                        );
                        return Task.CompletedTask;
                    }
                )
            );
        await app.StartAsync();

        Assert.True(
            meeting.Wait(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public async Task DoesWorkThatTakesNoSignal()
    {
        var sent = new TaskCompletionSource<Mail>();
        using var app =
            new TestedApp(
                new JobWorker<Mail>(
                    "mails",
                    new RamJobs<Mail>(new Mail("ada")),
                    async mail =>
                    {
                        await Task.Yield();
                        sent.TrySetResult(mail);
                    }
                )
            );
        await app.StartAsync();

        Assert.Equal(
            new Mail("ada"),
            await sent.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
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
                new JobWorker<Mail>(
                    "mails",
                    new RamJobs<Mail>(
                        clock.GetUtcNow,
                        new Mail("ada"),
                        new Mail("dev")
                    ),
                    (mail, _) =>
                    {
                        runs.Enqueue($"{mail.To} {clock.GetUtcNow() - start}");
                        if (runs.Count == 3)
                            lastRun.TrySetResult();
                        return
                            runs.Count == 1
                                ? throw new TimeoutException()
                                : Task.CompletedTask;
                    },
                    TimeSpan.FromSeconds(5),
                    clock
                )
            );
        await app.StartAsync();
        await lastRun.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(["ada 00:00:00", "dev 00:00:00", "ada 00:01:00"], runs);
    }

    [Fact]
    public async Task LogsErrorAtTenthAndLastTry()
    {
        var messages = new ConcurrentQueue<string>();
        var clock = new JumpingClock(DateTimeOffset.UnixEpoch);
        var failure = new TaskCompletionSource();
        var jobs =
            new RamJobs<Mail>(
                clock.GetUtcNow,
                new Mail("ada")
            );
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(
                            new MessageNotingLogger(messages)
                        )
                    )
                ),
                new JobWorker<Mail>(
                    "mails",
                    new AsJobs<Mail>(
                        jobs.DueJobs,
                        jobs.End,
                        jobs.Postpone,
                        async (job, cancel) =>
                        {
                            await jobs.Fail(job, cancel);
                            failure.TrySetResult();
                        }
                    ),
                    (_, _) => throw new TimeoutException(),
                    TimeSpan.FromSeconds(5),
                    clock
                )
            );
        await app.StartAsync();
        await failure.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(
            [
                .. new GrowingPauses()
                    .Select((pause, index) =>
                        $"Warning: A job of the job worker mails failed at try {index + 1}. "
                        + $"The next one comes after {pause}. System.TimeoutException"
                    ),
                "Error: A job of the job worker mails failed at try 10, its last one. System.TimeoutException"
            ],
            messages
                .Where(message => message.Contains("job worker"))
                .Select(message => message.Split(": The operation")[0])
        );
    }

    [Fact]
    public async Task PausesWhileStorageIsDown()
    {
        var steps = new ConcurrentQueue<string>();
        var sent = new TaskCompletionSource();
        var jobs = new RamJobs<Mail>(new Mail("ada"));
        using var app =
            new TestedApp(
                new JobWorker<Mail>(
                    "mails",
                    new AsJobs<Mail>(
                        jobs,
                        cancel =>
                        {
                            steps.Enqueue("ask");
                            return
                                steps.Count < 4
                                    ? throw new TimeoutException()
                                    : jobs.DueJobs(cancel);
                        }
                    ),
                    (_, _) =>
                    {
                        steps.Enqueue("work");
                        sent.TrySetResult();
                        return new TaskCompletionSource().Task;
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                    {
                        steps.Enqueue($"{wait}");
                        return TimeSpan.Zero;
                    })
                )
            );
        await app.StartAsync();
        await sent.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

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
                        new GivenLoggerProvider(
                            new MessageNotingLogger(messages)
                        )
                    )
                ),
                new JobWorker<Mail>(
                    "mails",
                    new AsJobs<Mail>(
                        new RamJobs<Mail>(),
                        _ => throw new TimeoutException()
                    ),
                    (_, _) => Task.CompletedTask,
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        pause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                )
            );
        await app.StartAsync();
        await pause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.StartsWith(
            "Error: The job worker mails could not ask for its jobs. System.TimeoutException",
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
                new JobWorker<Mail>(
                    "mails",
                    new AsJobs<Mail>(
                        new RamJobs<Mail>(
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
                    (mail, _) =>
                    {
                        steps.Enqueue($"send {mail.To}");
                        return Task.CompletedTask;
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                    {
                        steps.Enqueue($"{wait}");
                        return TimeSpan.Zero;
                    })
                )
            );
        await app.StartAsync();
        await end.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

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
                new JobWorker<Mail>(
                    "mails",
                    new AsJobs<Mail>(
                        new RamJobs<Mail>(new Mail("ada")),
                        (mail, _) =>
                        {
                            notes.Enqueue(mail);
                            throw new TimeoutException();
                        }
                    ),
                    (_, _) => Task.CompletedTask,
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        pause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                )
            );
        await app.StartAsync();
        await pause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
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
                new JobWorker<Mail>(
                    "mails",
                    new AsJobs<Mail>(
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
                    ),
                    (mail, _) =>
                    {
                        if (mail.To == "ada")
                            throw new TimeoutException();
                        sent.TrySetResult(mail);
                        return new TaskCompletionSource().Task;
                    }
                )
            );
        await app.StartAsync();

        Assert.Equal(
            new Mail("dev"),
            await sent.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public async Task StopsStartWithUselessPause()
    {
        using var app =
            new TestedApp(
                new JobWorker<Mail>(
                    "mails",
                    new RamJobs<Mail>(),
                    (_, _) => Task.CompletedTask,
                    TimeSpan.Zero
                )
            );

        Assert.Equal(
            "The job worker mails has a pause of 00:00:00. It needs one between 1 millisecond and 49 days.",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())
            ).Message
        );
    }
}
