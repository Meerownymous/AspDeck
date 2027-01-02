using System.Collections.Concurrent;
using AspDeck.Eluvion;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Retry;
using AspDeck.Testing;
using AspDeck.Tests.Job;
using AspDeck.Tests.Logger;
using OneOf;
using Replycate;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class TakingJobNonNullTests
{
    [Fact]
    public async Task MakesWishOfEachJob()
    {
        var notes = new List<string>();
        var work =
            new WishNoting<string>(notes)
                .Taking((Mail mail) => mail.To)
                .Value();
        await work(new Mail("ada"), CancellationToken.None);
        await work(new Mail("dev"), CancellationToken.None);

        Assert.Equal(["ada", "dev"], notes);
    }

    [Theory]
    [InlineData("plain", 0, "ended")]
    [InlineData("plain", 1, "1 failed, next after 00:01:00")]
    [InlineData("pause", 1, "1 failed, next after 00:01:00")]
    [InlineData("pause and clock", 1, "1 failed, next after 00:01:00")]
    public async Task RunsInJobs(string form, int position, string expected)
    {
        var outcome = new TaskCompletionSource<string>();
        var mails =
            new OutcomeNotingBacklog<Mail>(
                new DueJob<Mail>(new Mail("ada"), 0),
                outcome
            );
        var pause = TimeSpan.FromSeconds(1);
        var work =
            new OutcomeAtPosition<OneOf<Done, Unavailable>>(new Done(), new Unavailable("The printer is off."))
                .Taking((Mail _) => position);
        using var app =
            new TestedApp(
                form switch
                {
                    "plain" => new Jobs<Mail>("mails", mails, work),
                    "pause" => new Jobs<Mail>("mails", mails, work, pause),
                    _ => new Jobs<Mail>("mails", mails, work, pause, TimeProvider.System)
                }
            );
        await app.StartAsync();

        Assert.Equal(
            expected,
            await outcome.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task FailsWithSingleRefusal() =>
        Assert.Equal(
            "The use case refused: Conflict",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new OutcomeAtPosition<Conflict>(new Conflict("Busy"))
                        .Taking((Mail _) => 0)
                        .Value()(new Mail("ada"), CancellationToken.None)
                )
            ).Message
        );

    [Fact]
    public async Task FailsJobRefusedAtLastTry()
    {
        var outcome = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new OutcomeNotingBacklog<Mail>(
                        new DueJob<Mail>(new Mail("ada"), 0),
                        outcome
                    ),
                    new OutcomeAtPosition<OneOf<Done, Unavailable>>(new Unavailable("The printer is off."))
                        .Taking((Mail _) => 0)
                ).WithRetries(new SingleTry())
            );
        await app.StartAsync();

        Assert.Equal(
            "failed",
            await outcome.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task LogsRefusalWithoutItsContent()
    {
        var messages = new ConcurrentQueue<string>();
        var outcome = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new MessageNotingLogger(messages))
                    )
                ),
                new Jobs<Mail>(
                    "mails",
                    new OutcomeNotingBacklog<Mail>(
                        new DueJob<Mail>(new Mail("ada"), 0),
                        outcome
                    ),
                    new OutcomeAtPosition<OneOf<Done, NoSuch<string>>>(new NoSuch<string>("ada"))
                        .Taking((Mail _) => 0)
                )
            );
        await app.StartAsync();
        await outcome.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Equal(
            "Warning: One of the jobs mails failed at try 1. The next one comes after 00:01:00. "
            + "System.InvalidOperationException: The use case refused: NoSuch",
            Assert.Single(messages, message => message.StartsWith("Warning"))
                .Split(Environment.NewLine)[0]
        );
    }
}
