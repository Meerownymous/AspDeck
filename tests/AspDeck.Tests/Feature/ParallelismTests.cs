using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Clock;
using AspDeck.Tests.Job;
using AspDeck.Tests.Turn;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class ParallelismTests
{
    [Fact]
    public async Task DoesBlockingJobsAtOnce()
    {
        var met = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var meeting = new Barrier(2, _ => met.SetResult(true));
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new RamBacklog<int>(1, 2),
                    _ =>
                    {
                        meeting.SignalAndWait(
                            TimeSpan.FromSeconds(30)
                        );
                    }
                ).AtOnce(2)
            );
        await app.StartAsync();

        Assert.True(
            await met.Task.WaitAsync(
                TimeSpan.FromSeconds(30)
            )
        );
    }

    [Fact]
    public async Task KeepsToMaxJobsAtOnce()
    {
        var begins = new ConcurrentQueue<int>();
        foreach (var _ in Enumerable.Range(0, 20))
        {
            using var places = new SemaphoreSlim(4);
            using var done = new CountdownEvent(24);
            using var app =
                new TestedApp(
                    new Jobs<int>(
                        "numbers",
                        new RamBacklog<int>(
                            [
                                .. Enumerable.Range(0, 24)
                            ]
                        ),
                        async _ =>
                        {
                            begins.Enqueue(
                                await places.WaitAsync(0)
                                    ? 1
                                    : 0
                            );
                            await Task.Delay(1);
                            places.Release();
                            done.Signal();
                        }
                    ).AtOnce(4)
                );
            await app.StartAsync();
            done.Wait(
                TimeSpan.FromSeconds(10)
            );
        }

        Assert.Equal(20 * 24, begins.Sum());
    }

    [Fact]
    public async Task BeginsRunningJobNoSecondTime()
    {
        var begins = new ConcurrentQueue<int>();
        using var begun = new CountdownEvent(2);
        using var questions = new CountdownEvent(20);
        var numbers = new RamBacklog<int>(1, 2);
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new AsBacklog<int>(
                        numbers,
                        cancel =>
                        {
                            if (questions.IsSet is false)
                                questions.Signal();
                            return numbers.DueJobs(cancel);
                        }
                    ),
                    (number, cancel) =>
                    {
                        begins.Enqueue(number);
                        if (begun.IsSet is false)
                            begun.Signal();
                        return Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                    },
                    TimeSpan.FromMilliseconds(1)
                ).AtOnce(4)
            );
        await app.StartAsync();
        using var limit =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(10)
            );
        begun.Wait(limit.Token);
        questions.Wait(limit.Token);

        Assert.Equal([1, 2], begins.Order());
    }

    [Fact]
    public async Task BeginsUnequalCopyNoSecondTime()
    {
        var begins = new ConcurrentQueue<string>();
        using var begun = new CountdownEvent(1);
        using var questions = new CountdownEvent(20);
        using var app =
            new TestedApp(
                new Jobs<string[]>(
                    "parcels",
                    new AsBacklog<string[]>(
                        _ =>
                        {
                            if (questions.IsSet is false)
                                questions.Signal();
                            return Task.FromResult<IReadOnlyList<DueJob<string[]>>>(
                                [new(["tea"], 0)]
                            );
                        },
                        (_, _) => Task.CompletedTask,
                        (_, _, _, _) => Task.CompletedTask,
                        (_, _) => Task.CompletedTask
                    ),
                    (parcel, cancel) =>
                    {
                        begins.Enqueue(parcel[0]);
                        if (begun.IsSet is false)
                            begun.Signal();
                        return Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                    },
                    TimeSpan.FromMilliseconds(1)
                ).AtOnce(4)
            );
        await app.StartAsync();
        using var limit =
            new CancellationTokenSource(
                TimeSpan.FromSeconds(10)
            );
        begun.Wait(limit.Token);
        questions.Wait(limit.Token);

        Assert.Equal(["tea"], begins);
    }

    [Fact]
    public async Task DoesEachJobOnceWhileListsOverlap()
    {
        var sent = new ConcurrentQueue<int>();
        foreach (var round in Enumerable.Range(0, 20))
        {
            using var done = new CountdownEvent(30);
            var numbers =
                new RamBacklog<int>(
                    [
                        .. Enumerable.Range(round * 30, 30)
                    ]
                );
            using var app =
                new TestedApp(
                    new Jobs<int>(
                        "numbers",
                        new AsBacklog<int>(
                            numbers,
                            async cancel =>
                            [
                                .. (await numbers.DueJobs(cancel))
                                    .Take(6)
                            ]
                        ),
                        async number =>
                        {
                            await Task.Delay(number % 3);
                            sent.Enqueue(number);
                            if (done.IsSet is false)
                                done.Signal();
                        }
                    ).AtOnce(4)
                );
            await app.StartAsync();
            done.Wait(
                TimeSpan.FromSeconds(10)
            );
            await app.StopAsync();
        }

        Assert.Equal(
            Enumerable.Range(0, 20 * 30),
            sent.Order()
        );
    }

    [Fact]
    public async Task DoesNewJobsBesideHangingOne()
    {
        var orders = new ConcurrentQueue<int>([0]);
        var lastJob = new TaskCompletionSource();
        var numbers =
            new RamBacklog<int>(
                [
                    .. Enumerable.Range(0, 40)
                ]
            );
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new AsBacklog<int>(
                        numbers,
                        async cancel =>
                        [
                            .. (await numbers.DueJobs(cancel))
                                .Where(dueJob => orders.Contains(dueJob.Job))
                        ]
                    ),
                    async (number, cancel) =>
                    {
                        orders.Enqueue(number + 1);
                        if (number == 39)
                            lastJob.TrySetResult();
                        if (number == 0)
                            await Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                    },
                    TimeSpan.FromMilliseconds(1)
                ).AtOnce(2)
            );
        await app.StartAsync();

        Assert.True(
            await Task.WhenAny(
                lastJob.Task,
                Task.Delay(
                    TimeSpan.FromSeconds(10)
                )
            ) == lastJob.Task
        );
    }

    [Fact]
    public async Task AsksOnceForEachPauseBesideHangingJob()
    {
        var steps = new ConcurrentQueue<string>();
        var fourthPause = new TaskCompletionSource();
        var numbers = new RamBacklog<int>(1);
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new AsBacklog<int>(
                        numbers,
                        cancel =>
                        {
                            steps.Enqueue("ask");
                            return numbers.DueJobs(cancel);
                        }
                    ),
                    (_, cancel) => Task.Delay(Timeout.InfiniteTimeSpan, cancel),
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                    {
                        steps.Enqueue($"{wait}");
                        if (steps.Count == 8)
                            fourthPause.TrySetResult();
                        return steps.Count < 8 ? TimeSpan.Zero : Timeout.InfiniteTimeSpan;
                    })
                ).AtOnce(4)
            );
        await app.StartAsync();
        await fourthPause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(
            Enumerable.Repeat("ask 00:00:05", 4),
            steps
                .Chunk(2)
                .Select(pair => string.Join(" ", pair))
        );
    }

    [Fact]
    public async Task LeavesOthersAloneIfJobThrows()
    {
        var outcomes = new ConcurrentQueue<string>();
        using var noted = new CountdownEvent(4);
        var numbers = new RamBacklog<int>(1, 2, 3, 4);
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new AsBacklog<int>(
                        numbers.DueJobs,
                        async (number, cancel) =>
                        {
                            await numbers.End(number, cancel);
                            outcomes.Enqueue($"{number} ended");
                            noted.Signal();
                        },
                        async (number, failedTries, pause, cancel) =>
                        {
                            await numbers.Postpone(number, failedTries, pause, cancel);
                            outcomes.Enqueue($"{number} postponed");
                            noted.Signal();
                        },
                        numbers.Fail
                    ),
                    async number =>
                    {
                        await Task.Yield();
                        if (number == 2)
                            throw new TimeoutException();
                    }
                ).AtOnce(4)
            );
        await app.StartAsync();
        noted.Wait(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(["1 ended", "2 postponed", "3 ended", "4 ended"], outcomes.Order());
    }

    [Fact]
    public async Task BeginsNoJobUntilStorageTakesOutcome()
    {
        var steps = new ConcurrentQueue<string>();
        var secondWork = new TaskCompletionSource();
        var end = new TaskCompletionSource();
        var numbers = new RamBacklog<int>(1, 2, 3);
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new AsBacklog<int>(
                        numbers,
                        async (number, cancel) =>
                        {
                            steps.Enqueue($"note {number}");
                            if (steps.Count(step => step == "note 1") < 3)
                                throw new TimeoutException();
                            await numbers.End(number, cancel);
                            if (number == 3)
                                end.TrySetResult();
                        }
                    ),
                    async (number, _) =>
                    {
                        if (number == 2)
                            await secondWork.Task;
                        if (number == 3)
                            steps.Enqueue("work 3");
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                    {
                        secondWork.TrySetResult();
                        return wait == TimeSpan.FromSeconds(5) ? TimeSpan.FromMilliseconds(1) : wait;
                    })
                ).AtOnce(2)
            );
        await app.StartAsync();
        await end.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(
            ["note 1", "note 1", "note 1", "note 2", "note 3", "work 3"],
            steps
                .Take(3)
                .Concat(
                    steps
                        .Skip(3)
                        .Order()
                )
        );
    }

    [Fact]
    public async Task CallsStorageOneAtATime()
    {
        var overlaps = new ConcurrentQueue<string>();
        foreach (var _ in Enumerable.Range(0, 20))
        {
            using var free = new SemaphoreSlim(1);
            using var ended = new CountdownEvent(16);
            var numbers =
                new RamBacklog<int>(
                    [
                        .. Enumerable.Range(0, 16)
                    ]
                );
            using var app =
                new TestedApp(
                    new Jobs<int>(
                        "numbers",
                        new AsBacklog<int>(
                            async cancel =>
                            {
                                if (await free.WaitAsync(0, cancel) is false)
                                    overlaps.Enqueue("ask");
                                await Task.Yield();
                                free.Release();
                                return
                                [
                                    .. (await numbers.DueJobs(cancel))
                                        .Take(5)
                                ];
                            },
                            async (number, cancel) =>
                            {
                                if (await free.WaitAsync(0, cancel) is false)
                                    overlaps.Enqueue("end");
                                await Task.Delay(1, cancel);
                                await numbers.End(number, cancel);
                                free.Release();
                                ended.Signal();
                            },
                            numbers.Postpone,
                            numbers.Fail
                        ),
                        _ => Task.CompletedTask
                    ).AtOnce(4)
                );
            await app.StartAsync();
            using var limit =
                new CancellationTokenSource(
                    TimeSpan.FromSeconds(10)
                );
            ended.Wait(limit.Token);
            await app.StopAsync();
        }

        Assert.Empty(overlaps);
    }

    [Fact]
    public async Task WaitsAtStopForEachJobItSignals()
    {
        using var begun = new CountdownEvent(3);
        var ends = new ConcurrentQueue<int>();
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new RamBacklog<int>(1, 2, 3, 4),
                    async (number, cancel) =>
                    {
                        if (begun.IsSet is false)
                            begun.Signal();
                        await Task
                            .Delay(Timeout.InfiniteTimeSpan, cancel)
                            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                        await Task.Delay(number * 20, CancellationToken.None);
                        ends.Enqueue(number);
                    }
                ).AtOnce(3)
            );
        await app.StartAsync();
        begun.Wait(
            TimeSpan.FromSeconds(10)
        );
        await app.StopAsync();

        Assert.Equal([1, 2, 3], ends.Order());
    }

    [Fact]
    public async Task KeepsTurnUntilAllJobsAreDone()
    {
        var done = new ConcurrentQueue<int>();
        var doneAtTurnEnd = new TaskCompletionSource<int>();
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new RamBacklog<int>(1, 2, 3),
                    async number =>
                    {
                        await Task.Delay(number * 20);
                        done.Enqueue(number);
                    }
                ).WithTurns(
                    new AsTurns((_, _, span, _) =>
                    {
                        if (span == TimeSpan.Zero)
                            doneAtTurnEnd.TrySetResult(done.Count);
                        return Task.FromResult(true);
                    })
                ).AtOnce(3)
            );
        await app.StartAsync();

        Assert.Equal(
            3,
            await doneAtTurnEnd.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public async Task SignalsEachJobIfTurnIsLost()
    {
        using var begun = new CountdownEvent(3);
        using var signals = new CountdownEvent(3);
        var takes = new ConcurrentQueue<string>();
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new RamBacklog<int>(1, 2, 3),
                    async (_, cancel) =>
                    {
                        begun.Signal();
                        await Task
                            .Delay(Timeout.InfiniteTimeSpan, cancel)
                            .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                        signals.Signal();
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                        wait == TimeSpan.FromSeconds(20) ? TimeSpan.Zero : Timeout.InfiniteTimeSpan
                    )
                ).WithTurns(
                    new AsTurns((_, _, _, _) =>
                    {
                        takes.Enqueue("take");
                        if (takes.Count == 2)
                            begun.Wait(
                                TimeSpan.FromSeconds(10)
                            );
                        return Task.FromResult(takes.Count == 1);
                    })
                ).AtOnce(3)
            );
        await app.StartAsync();

        Assert.True(
            signals.Wait(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task StopsStartWithUselessNumber(int maxJobsAtOnce)
    {
        using var app =
            new TestedApp(
                new Jobs<int>("numbers", new RamBacklog<int>(), _ => Task.CompletedTask)
                    .AtOnce(maxJobsAtOnce)
            );

        Assert.Equal(
            $"The work on the jobs numbers does {maxJobsAtOnce} jobs at once. It needs a number of one or more.",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())
            ).Message
        );
    }

    [Theory]
    [InlineData("last one counts", 2)]
    [InlineData("other features behind", 2)]
    [InlineData("other environment", 1)]
    [InlineData("one", 1)]
    public async Task GoesWithOtherFeatures(string form, int expected)
    {
        var running = new ConcurrentDictionary<int, bool>();
        var mostAtOnce = new ConcurrentQueue<int>();
        using var done = new CountdownEvent(12);
        var jobs =
            new Jobs<int>(
                "numbers",
                new RamBacklog<int>(
                    [
                        .. Enumerable.Range(0, 12)
                    ]
                ),
                async number =>
                {
                    running[number] = true;
                    await Task.Delay(20);
                    mostAtOnce.Enqueue(running.Count);
                    running.TryRemove(number, out var _);
                    done.Signal();
                }
            );
        using var app =
            new TestedApp(
                form switch
                {
                    "last one counts" =>
                        jobs
                            .AtOnce(4)
                            .AtOnce(2),
                    "other features behind" =>
                        jobs
                            .AtOnce(2)
                            .WithRetries([])
                            .WithTurns(new RamTurns()),
                    "other environment" =>
                        new Jobs<int>(
                            jobs,
                            new Parallelism(4)
                                .In("Moon")
                        ),
                    _ => jobs.AtOnce(1)
                }
            );
        await app.StartAsync();
        done.Wait(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(expected, mostAtOnce.Max());
    }

    [Fact]
    public async Task KeepsOrderWithOneAtOnce()
    {
        var steps = new ConcurrentQueue<int>();
        using var done = new CountdownEvent(20);
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new RamBacklog<int>(
                        [
                            .. Enumerable.Range(0, 20)
                        ]
                    ),
                    async number =>
                    {
                        await Task.Yield();
                        steps.Enqueue(number);
                        done.Signal();
                    }
                ).AtOnce(1)
            );
        await app.StartAsync();
        done.Wait(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(
            Enumerable.Range(0, 20),
            steps
        );
    }

    [Fact]
    public async Task BeginsNoWaitingJobOnceTurnIsLost()
    {
        var begins = new ConcurrentQueue<int>();
        using var begun = new CountdownEvent(3);
        var pause = new TaskCompletionSource();
        var takes = new ConcurrentQueue<string>();
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new RamBacklog<int>(1, 2, 3, 4),
                    async (number, cancel) =>
                    {
                        begins.Enqueue(number);
                        if (begun.IsSet is false)
                            begun.Signal();
                        await Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(wait =>
                    {
                        if (wait == TimeSpan.FromSeconds(5) && begun.IsSet)
                            pause.TrySetResult();
                        return wait == TimeSpan.FromSeconds(20) ? TimeSpan.Zero : Timeout.InfiniteTimeSpan;
                    })
                ).WithTurns(
                    new AsTurns((_, _, _, _) =>
                    {
                        takes.Enqueue("take");
                        if (takes.Count == 2)
                            begun.Wait(
                                TimeSpan.FromSeconds(10)
                            );
                        return Task.FromResult(takes.Count == 1);
                    })
                ).AtOnce(3)
            );
        await app.StartAsync();
        await pause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal([1, 2, 3], begins.Order());
    }

    [Fact]
    public async Task AsksAgainIfStorageIsDownBesideJob()
    {
        var questions = new ConcurrentQueue<string>();
        var secondJob = new TaskCompletionSource<int>();
        var numbers = new RamBacklog<int>(1, 2);
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new AsBacklog<int>(
                        numbers,
                        async cancel =>
                        {
                            questions.Enqueue("ask");
                            if (questions.Count == 2)
                                throw new TimeoutException();
                            return
                            [
                                .. (await numbers.DueJobs(cancel))
                                    .Take(questions.Count)
                            ];
                        }
                    ),
                    async (number, cancel) =>
                    {
                        if (number == 2)
                            secondJob.TrySetResult(number);
                        await Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                    },
                    TimeSpan.FromMilliseconds(1)
                ).AtOnce(2)
            );
        await app.StartAsync();

        Assert.Equal(
            2,
            await secondJob.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public async Task NotesEachEndOnceMoreAtStop()
    {
        var notes = new ConcurrentQueue<int>();
        var pause = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new AsBacklog<int>(
                        new RamBacklog<int>(1, 2, 3),
                        (number, _) =>
                        {
                            notes.Enqueue(number);
                            throw new TimeoutException();
                        }
                    ),
                    async (number, cancel) =>
                    {
                        if (number > 1)
                            await Task
                                .Delay(Timeout.InfiniteTimeSpan, cancel)
                                .ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing);
                    },
                    TimeSpan.FromSeconds(5),
                    new WaitChangingClock(_ =>
                    {
                        if (notes.IsEmpty is false)
                            pause.TrySetResult();
                        return Timeout.InfiniteTimeSpan;
                    })
                ).AtOnce(3)
            );
        await app.StartAsync();
        await pause.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        await app.StopAsync();

        Assert.Equal([1, 1, 2, 3], notes.Order());
    }

    [Fact]
    public async Task BeginsJobTwiceInListOnce()
    {
        var begins = new ConcurrentQueue<int>();
        using var begun = new CountdownEvent(2);
        using var app =
            new TestedApp(
                new Jobs<int>(
                    "numbers",
                    new AsBacklog<int>(
                        new RamBacklog<int>(),
                        _ =>
                            Task.FromResult<IReadOnlyList<DueJob<int>>>(
                                [
                                    new(1, 0),
                                    new(1, 0),
                                    new(2, 0)
                                ]
                            )
                    ),
                    (number, cancel) =>
                    {
                        begins.Enqueue(number);
                        if (begun.IsSet is false)
                            begun.Signal();
                        return Task.Delay(Timeout.InfiniteTimeSpan, cancel);
                    }
                ).AtOnce(3)
            );
        await app.StartAsync();
        begun.Wait(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal([1, 2], begins.Order());
    }
}
