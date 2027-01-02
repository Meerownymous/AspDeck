using AspDeck.Eluvion;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Testing;
using AspDeck.Tests.Logger;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class WishlessNonNullTests
{
    [Theory]
    [InlineData("pause")]
    [InlineData("times")]
    public async Task RunsInCycle(string form)
    {
        var run = new TaskCompletionSource();
        var check =
            new DatabaseCheck(
                new LambdaDatabase(_ =>
                {
                    run.TrySetResult();
                    return Task.CompletedTask;
                })
            );
        using var app =
            new TestedApp(
                form == "pause"
                    ? new Cycle(
                        "check",
                        TimeSpan.FromDays(1)
                    ).Doing(check)
                    : new Cycle(
                        "check",
                        new JumpingClock(DateTimeOffset.UnixEpoch)
                    ).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
                        .Doing(check)
            );
        await app.StartAsync();
        await run.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(run.Task.IsCompletedSuccessfully);
    }

    [Fact]
    public async Task LogsRefusalInCycle()
    {
        var failure = new TaskCompletionSource<string>();
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new ErrorNotingLogger(failure))
                    )
                ),
                new Cycle(
                    "check",
                    TimeSpan.FromDays(1)
                ).Doing(new DatabaseCheck(new LambdaDatabase(_ => throw new TimeoutException())))
            );
        await app.StartAsync();

        Assert.Contains(
            "The work refused: Unavailable",
            await failure.Task.WaitAsync(TimeSpan.FromSeconds(10))
        );
    }
}
