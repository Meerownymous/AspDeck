using System.Collections.Concurrent;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Retry;
using AspDeck.Testing;
using AspDeck.Tests.Job;
using AspDeck.Tests.Logger;
using Xunit;

namespace AspDeck.Tests.Feature;

public sealed class RetriesTests
{
    [Fact]
    public async Task FailJobAfterSingleTry()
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
                    new Retries(new SingleTry())
                ).Doing(_ => throw new TimeoutException())
            );
        await app.StartAsync();

        Assert.Equal(
            "failed",
            await outcome.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task PostponeJobWithoutEnd()
    {
        var outcome = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new OutcomeNotingBacklog<Mail>(
                        new DueJob<Mail>(new Mail("ada"), 5000),
                        outcome
                    )
                ).WithRetries(new EndlessTries())
                    .Doing(_ => throw new TimeoutException())
            );
        await app.StartAsync();

        Assert.Equal(
            "5001 failed, next after 04:16:00",
            await outcome.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Theory]
    [InlineData(0, "1 failed, next after 00:01:00")]
    [InlineData(1, "2 failed, next after 00:05:00")]
    [InlineData(2, "failed")]
    [InlineData(7, "failed")]
    public async Task CountPausesByFailedTries(int failedTries, string expected)
    {
        var outcome = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new OutcomeNotingBacklog<Mail>(
                        new DueJob<Mail>(new Mail("ada"), failedTries),
                        outcome
                    )
                ).WithRetries(
                    [
                        TimeSpan.FromMinutes(1),
                        TimeSpan.FromMinutes(5)
                    ]
                ).Doing(_ => throw new TimeoutException())
            );
        await app.StartAsync();

        Assert.Equal(
            expected,
            await outcome.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Theory]
    [InlineData(true, "failed")]
    [InlineData(false, "1 failed, next after 00:01:00")]
    public async Task ChooseByException(bool declined, string expected)
    {
        var outcome = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new OutcomeNotingBacklog<Mail>(
                        new DueJob<Mail>(new Mail("ada"), 0),
                        outcome
                    )
                ).WithRetries(failure => failure is UnauthorizedAccessException ? new SingleTry() : new GrowingPauses())
                    .Doing(_ => declined ? throw new UnauthorizedAccessException() : throw new TimeoutException())
            );
        await app.StartAsync();

        Assert.Equal(
            expected,
            await outcome.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task FailJobIfTheyThrow()
    {
        var outcome = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new OutcomeNotingBacklog<Mail>(
                        new DueJob<Mail>(new Mail("ada"), 0),
                        outcome
                    )
                ).WithRetries(_ => throw new FormatException())
                    .Doing(_ => throw new TimeoutException())
            );
        await app.StartAsync();

        Assert.Equal(
            "failed",
            await outcome.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Theory]
    [InlineData(-36_000_000_000)]
    [InlineData(0)]
    [InlineData(long.MaxValue)]
    public async Task FailJobAtUselessPause(long ticks)
    {
        var outcome = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new OutcomeNotingBacklog<Mail>(
                        new DueJob<Mail>(new Mail("ada"), 0),
                        outcome
                    )
                ).WithRetries(
                    [
                        TimeSpan.FromTicks(ticks)
                    ]
                ).Doing(_ => throw new TimeoutException())
            );
        await app.StartAsync();

        Assert.Equal(
            "failed",
            await outcome.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task LogThatTheyThrow()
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
                    )
                ).WithRetries(_ => throw new FormatException())
                    .Doing(_ => throw new TimeoutException())
            );
        await app.StartAsync();
        await outcome.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.Single(
            messages,
            message =>
                message.StartsWith(
                    "Error: The work on the jobs mails could not tell when to try a job again. System.FormatException"
                )
        );
    }

    [Fact]
    public async Task ReplaceEarlierOnes()
    {
        var outcome = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Jobs<Mail>(
                    "mails",
                    new OutcomeNotingBacklog<Mail>(
                        new DueJob<Mail>(new Mail("ada"), 0),
                        outcome
                    )
                ).WithRetries(new EndlessTries())
                    .WithRetries(new SingleTry())
                    .Doing(_ => throw new TimeoutException())
            );
        await app.StartAsync();

        Assert.Equal(
            "failed",
            await outcome.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }

    [Fact]
    public async Task HoldInTheirEnvironmentAlone()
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
                    new Retries(new SingleTry())
                        .In("Desk")
                ).Doing(_ => throw new TimeoutException())
            );
        await app.StartAsync();

        Assert.Equal(
            "1 failed, next after 00:01:00",
            await outcome.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }
}
