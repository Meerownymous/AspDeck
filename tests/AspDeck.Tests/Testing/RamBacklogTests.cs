using System.Collections.Concurrent;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Clock;
using AspDeck.Tests.Job;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Testing;

public sealed class RamBacklogTests
{
    [Fact]
    public async Task GivesJobsInTheirOrder() =>
        Assert.Equal(
            [new(3, 0), new(1, 0), new(2, 0)],
            await new RamBacklog<int>(3, 1, 2)
                .DueJobs()
        );

    [Fact]
    public async Task GivesJobThatJoinsLater()
    {
        var mails = new ConcurrentQueue<Mail>();
        var backlog = new RamBacklog<Mail>(mails);
        await backlog.DueJobs();
        mails.Enqueue(new Mail("ada"));

        Assert.Equal(
            [
                new(new Mail("ada"), 0)
            ],
            await backlog.DueJobs()
        );
    }

    [Fact]
    public async Task GivesLongestWaitingJobFirst()
    {
        var now = DateTimeOffset.UnixEpoch;
        var mails = new ConcurrentQueue<Mail>([new Mail("late"), new Mail("early")]);
        var backlog = new RamBacklog<Mail>(new GivenWallClock(() => now), mails);
        await backlog.Postpone(
            new Mail("late"),
            1,
            TimeSpan.FromSeconds(20)
        );
        await backlog.Postpone(
            new Mail("early"),
            1,
            TimeSpan.FromSeconds(10)
        );
        now += TimeSpan.FromSeconds(30);
        mails.Enqueue(new Mail("new"));

        Assert.Equal(
            ["early", "late", "new"],
            (
                await backlog.DueJobs()
            ).Select(due => due.Job.To)
        );
    }

    [Fact]
    public async Task GivesEqualJobsOnce() =>
        Assert.Single(
            await new RamBacklog<Mail>(
                new Mail("ada"),
                new Mail("ada")
            ).DueJobs()
        );

    [Fact]
    public async Task GivesRunningJobAgain()
    {
        var backlog = new RamBacklog<int>(1, 2);
        var dueJobs = await backlog.DueJobs();

        Assert.Equal(dueJobs, await backlog.DueJobs());
    }

    [Theory]
    [InlineData(59, 0)]
    [InlineData(60, 1)]
    public async Task GivesPostponedJobAfterPause(int seconds, int count)
    {
        var now = DateTimeOffset.UnixEpoch;
        var backlog = new RamBacklog<int>(new GivenWallClock(() => now), 1);
        await backlog.Postpone(
            1,
            3,
            TimeSpan.FromMinutes(1)
        );
        now += TimeSpan.FromSeconds(seconds);

        Assert.Equal(
            Enumerable.Repeat(new DueJob<int>(1, 3), count),
            await backlog.DueJobs()
        );
    }

    [Theory]
    [InlineData("end")]
    [InlineData("fail")]
    [InlineData("end, end")]
    [InlineData("fail, fail")]
    [InlineData("end, fail")]
    [InlineData("end, postpone")]
    [InlineData("fail, postpone")]
    [InlineData("postpone, postpone, end")]
    public async Task GivesNoJobThatIsOver(string calls)
    {
        var now = DateTimeOffset.UnixEpoch;
        var minute = TimeSpan.FromMinutes(1);
        var backlog = new RamBacklog<int>(new GivenWallClock(() => now), 1);
        foreach (var call in calls.Split(", "))
            await (
                call switch
                {
                    "end" => backlog.End(1),
                    "fail" => backlog.Fail(1),
                    _ => backlog.Postpone(1, 1, minute)
                }
            );
        now += TimeSpan.FromDays(365);

        Assert.Empty(await backlog.DueJobs());
    }

    [Theory]
    [InlineData("due jobs")]
    [InlineData("end")]
    [InlineData("postpone")]
    [InlineData("fail")]
    public async Task EndsOnSignalOfCancel(string call)
    {
        var backlog = new RamBacklog<int>(1);
        var cancel = new CancellationToken(true);
        var minute = TimeSpan.FromMinutes(1);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            call switch
            {
                "due jobs" => backlog.DueJobs(cancel),
                "end" => backlog.End(1, cancel),
                "postpone" => backlog.Postpone(1, 1, minute, cancel),
                _ => backlog.Fail(1, cancel)
            }
        );
    }

    [Fact]
    public async Task LosesNoEndOfSeveralAtOnce()
    {
        var leftCounts = new List<int>();
        foreach (var _ in Enumerable.Range(0, 20))
        {
            var backlog =
                new RamBacklog<int>(
                    Enumerable.Range(0, 800)
                        .ToArray()
                );
            using var gate = new Barrier(8);
            var ends =
                Enumerable.Range(0, 8)
                    .Select(racer =>
                        Task.Factory.StartNew(
                            async () =>
                            {
                                gate.SignalAndWait();
                                foreach (var number in Enumerable.Range(racer * 100, 100))
                                    await backlog.End(number);
                            },
                            TaskCreationOptions.LongRunning
                        ).Unwrap()
                    ).ToArray();
            await Task.WhenAll(ends);
            leftCounts.Add(
                (
                    await backlog.DueJobs()
                ).Count
            );
        }

        Assert.Equal(
            Enumerable.Repeat(0, 20),
            leftCounts
        );
    }

    [Fact]
    public async Task SendsMailOfOrder()
    {
        var mails = new ConcurrentQueue<Mail>();
        var sent = new TaskCompletionSource<Mail>();
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/orders/{customer}", (string customer) => mails.Enqueue(new Mail(customer)))
                ),
                new Jobs<Mail>(
                    "mails",
                    new RamBacklog<Mail>(mails),
                    (mail, _) =>
                    {
                        sent.TrySetResult(mail);
                        return Task.CompletedTask;
                    },
                    TimeSpan.FromMilliseconds(10)
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.PostAsync("/orders/ada", new StringContent(""));

        Assert.Equal(
            new Mail("ada"),
            await sent.Task.WaitAsync(
                TimeSpan.FromSeconds(10)
            )
        );
    }

    [Fact]
    public async Task SendsEachMailOnceFromTwoServers()
    {
        var sent = new ConcurrentQueue<string>();
        var bothStarted = new TaskCompletionSource();
        var allSent = new TaskCompletionSource();
        var delivery =
            new Jobs<Mail>(
                "mails",
                new RamBacklog<Mail>(
                    new Mail("ada"),
                    new Mail("dev")
                ),
                async (mail, _) =>
                {
                    await bothStarted.Task;
                    sent.Enqueue(mail.To);
                    if (mail.To == "dev")
                        allSent.TrySetResult();
                },
                TimeSpan.FromMilliseconds(10),
                new RamTurns()
            );
        using var first = new TestedApp(delivery);
        using var second = new TestedApp(delivery);
        await first.StartAsync();
        await second.StartAsync();
        await Task.Delay(100);
        bothStarted.SetResult();
        await allSent.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );
        await first.StopAsync();
        await second.StopAsync();

        Assert.Equal(["ada", "dev"], sent);
    }

    [Fact]
    public async Task TriesFailedMailAgainAfterMinute()
    {
        var start = new DateTimeOffset(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);
        var clock = new JumpingClock(start);
        var tries = new ConcurrentQueue<string>();
        var sent = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new RamBacklog<Mail>(clock, new Mail("ada")),
                    (_, _) =>
                    {
                        tries.Enqueue($"{clock.GetUtcNow() - start}");
                        if (tries.Count == 1)
                            throw new TimeoutException();
                        sent.TrySetResult();
                        return Task.CompletedTask;
                    },
                    TimeSpan.FromSeconds(5),
                    clock
                )
            );
        await app.StartAsync();
        await sent.Task.WaitAsync(
            TimeSpan.FromSeconds(10)
        );

        Assert.Equal(["00:00:00", "00:01:00"], tries);
    }
}
