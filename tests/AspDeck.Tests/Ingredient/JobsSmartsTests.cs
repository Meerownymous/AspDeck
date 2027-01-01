using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Retry;
using AspDeck.Testing;
using AspDeck.Tests.Clock;
using AspDeck.Tests.Job;
using AspDeck.Tests.Turn;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class JobsSmartsTests
{
    [Fact]
    public async Task DoesEachJobOnceInTwoApps()
    {
        var sent = new ConcurrentQueue<string>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            using var asking = new CountdownEvent(2);
            using var idle = new CountdownEvent(2);
            var ramTurns = new RamTurns();
            var turns =
                new AsTurns(async (name, holder, span, cancel) =>
                {
                    if (gate.Task.IsCompleted is false)
                        asking.Signal();
                    await gate.Task;
                    return await ramTurns.Take(name, holder, span, cancel);
                });
            var ramMails =
                new RamBacklog<Mail>(
                    Enumerable.Range(0, 6)
                        .Select(number => new Mail($"{round}-{number}"))
                        .ToArray()
                );
            var mails =
                new AsBacklog<Mail>(
                    ramMails,
                    async cancel =>
                    [
                        .. (await ramMails.DueJobs(cancel))
                            .Take(2)
                    ]
                );
            var apps =
                Enumerable.Range(0, 2)
                    .Select(_ =>
                        new TestedApp(
                            new Jobs<Mail>(
                                "mails",
                                mails,
                                async (mail, _) =>
                                {
                                    await Task.Yield();
                                    sent.Enqueue(mail.To);
                                },
                                TimeSpan.FromSeconds(5),
                                new WaitChangingClock(wait =>
                                {
                                    var done =
                                        wait == TimeSpan.FromSeconds(5)
                                        && sent.Count == (round + 1) * 6;
                                    if (done)
                                        idle.Signal();
                                    return
                                        wait == TimeSpan.FromSeconds(5) && done is false
                                            ? TimeSpan.FromMilliseconds(1)
                                            : Timeout.InfiniteTimeSpan;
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
            idle.Wait(limit.Token);
            foreach (var app in apps)
                app.Dispose();
        }

        Assert.Equal(
            Enumerable.Range(0, 20)
                .SelectMany(round =>
                    Enumerable.Range(0, 6)
                        .Select(number => $"{round}-{number}")
                ),
            sent
        );
    }

    [Fact]
    public async Task LeavesLaterJobToOtherApp()
    {
        var sent = new ConcurrentQueue<string>();
        var asks = new ConcurrentQueue<string>();
        var idle = new TaskCompletionSource();
        var end = new TaskCompletionSource();
        var turns = new RamTurns(new GivenWallClock(() => DateTimeOffset.UnixEpoch));
        var mails =
            new AsBacklog<Mail>(
                new RamBacklog<Mail>(),
                _ =>
                {
                    asks.Enqueue("ask");
                    return
                        Task.FromResult<IReadOnlyList<DueJob<Mail>>>(
                            asks.Count switch
                            {
                                1 => [new(new Mail("ada"), 0)],
                                3 => [new(new Mail("dev"), 0)],
                                _ => []
                            }
                        );
                }
            );
        using var first =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    mails,
                    (mail, _) =>
                    {
                        sent.Enqueue($"first {mail.To}");
                        return Task.CompletedTask;
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                    {
                        if (wait == TimeSpan.FromSeconds(5))
                            idle.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                ).WithTurns(turns)
            );
        using var second =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    mails,
                    mail =>
                    {
                        sent.Enqueue($"second {mail.To}");
                        end.TrySetResult();
                        return Task.CompletedTask;
                    }
                ).WithTurns(turns)
            );
        await first.StartAsync();
        await idle.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        await second.StartAsync();
        await end.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(["first ada", "second dev"], sent);
    }

    [Fact]
    public async Task GivesTurnBackBehindLateRenewal()
    {
        var steps = new ConcurrentQueue<string>();
        var takes = new ConcurrentQueue<TimeSpan>();
        var renewal = new TaskCompletionSource();
        var end = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new RamBacklog<Mail>(new Mail("ada")),
                    (_, _) => renewal.Task,
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                        wait == TimeSpan.FromSeconds(20) ? TimeSpan.Zero : Timeout.InfiniteTimeSpan
                    )
                ).WithTurns(
                    new AsTurns(async (_, _, span, cancel) =>
                    {
                        takes.Enqueue(span);
                        if (takes.Count == 2)
                        {
                            renewal.TrySetResult();
                            await Task
                                .Delay(Timeout.InfiniteTimeSpan, cancel)
                                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                            await Task.Delay(50);
                            steps.Enqueue("renewed");
                        }
                        if (span == TimeSpan.Zero)
                        {
                            steps.Enqueue("given back");
                            end.TrySetResult();
                        }
                        return true;
                    })
                )
            );
        await app.StartAsync();
        await end.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(
            ["renewed", "given back"],
            steps.Take(2)
        );
    }

    [Fact]
    public async Task DoesJobOfCrashedServer()
    {
        var start = new DateTimeOffset(2026, 1, 10, 3, 0, 0, TimeSpan.Zero);
        var now = start;
        var beginning = new TaskCompletionSource();
        var secondRun = new TaskCompletionSource<string>();
        var turns = new RamTurns(new GivenWallClock(() => now));
        var mails = new RamBacklog<Mail>(new Mail("ada"));
        using var crashed =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    mails,
                    (_, _) =>
                    {
                        beginning.TrySetResult();
                        return new TaskCompletionSource().Task;
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(Timeout.InfiniteTimeSpan)
                ).WithTurns(turns)
            );
        using var second =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    mails,
                    (mail, _) =>
                    {
                        secondRun.TrySetResult($"{mail.To} after {now - start}");
                        return new TaskCompletionSource().Task;
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                    {
                        if (wait == TimeSpan.FromSeconds(5))
                            now += wait;
                        return wait == TimeSpan.FromSeconds(5) ? TimeSpan.Zero : Timeout.InfiniteTimeSpan;
                    })
                ).WithTurns(turns)
            );
        await crashed.StartAsync();
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        await second.StartAsync();

        Assert.Equal(
            "ada after 00:01:00",
            await secondRun.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public async Task GivesTurnBackAtStop()
    {
        var beginning = new TaskCompletionSource();
        var turns = new RamTurns(new GivenWallClock(() => DateTimeOffset.UnixEpoch));
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new RamBacklog<Mail>(new Mail("ada")),
                    (_, cancel) =>
                    {
                        beginning.TrySetResult();
                        return Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                    }
                ).WithTurns(turns)
            );
        await app.StartAsync();
        await beginning.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        await app.StopAsync();

        Assert.True(
            await turns.Take(
                "jobs mails",
                Guid.NewGuid(),
                TimeSpan.FromMinutes(1)
            )
        );
    }

    [Theory]
    [InlineData("00:00:05")]
    [InlineData("01:00:00")]
    public async Task HasTurnWhileItAsksAndWorks(string pause)
    {
        var steps = new ConcurrentQueue<string>();
        var end = new TaskCompletionSource();
        var mails = new RamBacklog<Mail>(new Mail("ada"));
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new AsBacklog<Mail>(
                        mails,
                        cancel =>
                        {
                            steps.Enqueue("ask");
                            return mails.DueJobs(cancel);
                        }
                    ),
                    (_, _) =>
                    {
                        steps.Enqueue("work");
                        return Task.CompletedTask;
                    },
                    TimeSpan.Parse(pause)
                ).WithTurns(
                    new AsTurns((name, _, span, _) =>
                    {
                        steps.Enqueue($"{name} {span}");
                        if (span == TimeSpan.Zero)
                            end.TrySetResult();
                        return Task.FromResult(true);
                    })
                )
            );
        await app.StartAsync();
        await end.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(
            ["jobs mails 00:01:00", "ask", "work", "jobs mails 00:00:00"],
            steps.Take(4)
        );
    }

    [Fact]
    public async Task LeavesJobsToOthersOnceTurnIsLost()
    {
        var steps = new ConcurrentQueue<string>();
        var takes = new ConcurrentQueue<string>();
        var beginning = new TaskCompletionSource();
        var pause = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new AsBacklog<Mail>(
                        _ =>
                            Task.FromResult<IReadOnlyList<DueJob<Mail>>>(
                                [
                                    new(new Mail("ada"), 0),
                                    new(new Mail("dev"), 0)
                                ]
                            ),
                        (_, _) =>
                        {
                            steps.Enqueue("end");
                            return Task.CompletedTask;
                        },
                        (_, _, _, _) =>
                        {
                            steps.Enqueue("postpone");
                            return Task.CompletedTask;
                        },
                        (_, _) =>
                        {
                            steps.Enqueue("fail");
                            return Task.CompletedTask;
                        }
                    ),
                    (mail, cancel) =>
                    {
                        steps.Enqueue(mail.To);
                        beginning.TrySetResult();
                        return Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                    {
                        if (wait == TimeSpan.FromSeconds(5))
                            pause.TrySetResult();
                        return wait == TimeSpan.FromSeconds(20) ? TimeSpan.Zero : Timeout.InfiniteTimeSpan;
                    })
                ).WithTurns(
                    new AsTurns(async (_, _, _, _) =>
                    {
                        takes.Enqueue("take");
                        if (takes.Count == 2)
                            await beginning.Task;
                        return takes.Count == 1;
                    })
                )
            );
        await app.StartAsync();
        await pause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(["ada"], steps);
    }

    [Fact]
    public async Task NotesEndOfDoneJobThoughTurnIsLost()
    {
        var takes = new ConcurrentQueue<string>();
        var signal = new TaskCompletionSource<CancellationToken>();
        var lateNotes = new ConcurrentQueue<Mail>();
        var end = new TaskCompletionSource<Mail>();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new AsBacklog<Mail>(
                        new RamBacklog<Mail>(new Mail("ada")),
                        async (mail, _) =>
                        {
                            if ((await signal.Task).IsCancellationRequested)
                                lateNotes.Enqueue(mail);
                            if (lateNotes.Count < 3)
                                throw new TimeoutException();
                            end.TrySetResult(mail);
                        }
                    ),
                    (_, cancel) =>
                    {
                        signal.TrySetResult(cancel);
                        return Task.CompletedTask;
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                        wait == TimeSpan.FromSeconds(10) ? Timeout.InfiniteTimeSpan : TimeSpan.FromMilliseconds(1)
                    )
                ).WithTurns(
                    new AsTurns(async (_, _, _, _) =>
                    {
                        takes.Enqueue("take");
                        if (takes.Count > 1)
                            await signal.Task;
                        return takes.Count == 1;
                    })
                )
            );
        await app.StartAsync();

        Assert.Equal(
            new Mail("ada"),
            await end.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public async Task DoesNoJobWhileTurnsAreDown()
    {
        var steps = new ConcurrentQueue<string>();
        var sent = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new RamBacklog<Mail>(new Mail("ada")),
                    (_, _) =>
                    {
                        steps.Enqueue("work");
                        sent.TrySetResult();
                        return new TaskCompletionSource().Task;
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                    {
                        if (wait == TimeSpan.FromSeconds(5))
                            steps.Enqueue($"{wait}");
                        return wait == TimeSpan.FromSeconds(5) ? TimeSpan.Zero : Timeout.InfiniteTimeSpan;
                    })
                ).WithTurns(
                    new AsTurns((_, _, _, _) =>
                    {
                        steps.Enqueue("take");
                        return steps.Count == 1 ? throw new TimeoutException() : Task.FromResult(true);
                    })
                )
            );
        await app.StartAsync();
        await sent.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(["take", "00:00:05", "take", "work"], steps);
    }

    [Fact]
    public async Task WorksBesideCycleOfSameName()
    {
        using var meeting = new CountdownEvent(2);
        var turns = new RamTurns();
        using var app =
            new TestedApp(
                new Cycle(
                    "mails",
                    TimeSpan.FromDays(1),
                    () =>
                    {
                        meeting.Signal();
                        meeting.Wait(
                            TimeSpan.FromSeconds(10)
                        );
                    }
                ).WithTurns(turns),
                new Jobs<Mail>(
                    "mails",
                    new RamBacklog<Mail>(new Mail("ada")),
                    _ =>
                    {
                        meeting.Signal();
                        meeting.Wait(
                            TimeSpan.FromSeconds(10)
                        );
                        return Task.CompletedTask;
                    }
                ).WithTurns(turns)
            );
        await app.StartAsync();

        Assert.True(
            meeting.Wait(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Theory]
    [InlineData("turns last", "failed in turn")]
    [InlineData("retries last", "failed in turn")]
    [InlineData("two turns", "1 failed, next after 00:01:00 in turn")]
    [InlineData("turns in constructor first", "1 failed, next after 00:01:00 in turn")]
    [InlineData("other environment", "1 failed, next after 00:01:00")]
    public async Task GoesWithOtherFeatures(string form, string expected)
    {
        var takes = new ConcurrentQueue<string>();
        var outcome = new TaskCompletionSource<string>();
        var turns =
            new AsTurns((_, _, _, _) =>
            {
                takes.Enqueue(" in turn");
                return Task.FromResult(true);
            });
        var jobs =
            new Jobs<Mail>(
                "mails",
                new OutcomeNotingBacklog<Mail>(
                    new DueJob<Mail>(new Mail("ada"), 0),
                    outcome
                ),
                _ => throw new TimeoutException()
            );
        using var app =
            new TestedApp(
                form switch
                {
                    "turns last" =>
                        jobs
                            .WithRetries(new SingleTry())
                            .WithTurns(turns),
                    "retries last" =>
                        jobs
                            .WithTurns(turns)
                            .WithRetries(new SingleTry()),
                    "two turns" =>
                        jobs
                            .WithTurns(new RamTurns())
                            .WithTurns(turns),
                    "turns in constructor first" =>
                        new Jobs<Mail>(
                            "mails",
                            new OutcomeNotingBacklog<Mail>(
                                new DueJob<Mail>(new Mail("ada"), 0),
                                outcome
                            ),
                            _ => throw new TimeoutException(),
                            new RamTurns()
                        ).WithTurns(turns),
                    _ =>
                        new Jobs<Mail>(
                            jobs,
                            new TurnTaking(turns)
                                .In("Moon")
                        )
                }
            );
        await app.StartAsync();
        await outcome.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(
            expected,
            string.Concat(
                takes
                    .Take(1)
                    .Prepend(await outcome.Task)
            )
        );
    }
}
