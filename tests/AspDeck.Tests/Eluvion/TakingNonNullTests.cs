using AspDeck.Eluvion;
using AspDeck.Ingredient;
using AspDeck.Setting;
using AspDeck.Testing;
using OneOf;
using Replycate;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class TakingNonNullTests
{
    [Fact]
    public async Task HandsSameWishToEachRun()
    {
        var notes = new List<int>();
        var wishes = new Queue<int>([7, 8]);
        var work =
            new WishNoting<int>(notes)
                .Taking(wishes.Dequeue)
                .Value();
        await work(CancellationToken.None);
        await work(CancellationToken.None);

        Assert.Equal([7, 7], notes);
    }

    [Theory]
    [InlineData("pause")]
    [InlineData("pause and clock")]
    [InlineData("times")]
    public async Task RunsInCycle(string form)
    {
        var run = new TaskCompletionSource();
        var work =
            new DatabaseCheck(
                new LambdaDatabase(_ =>
                {
                    run.TrySetResult();
                    return Task.CompletedTask;
                })
            ).Taking(ValueTuple.Create);
        using var app =
            new TestedApp(
                form switch
                {
                    "pause" =>
                        new Cycle(
                            "check",
                            TimeSpan.FromDays(1),
                            work
                        ),
                    "pause and clock" =>
                        new Cycle(
                            "check",
                            TimeSpan.FromDays(1),
                            work,
                            TimeProvider.System
                        ),
                    _ =>
                        new Cycle(
                            "check",
                            work,
                            new JumpingClock(DateTimeOffset.UnixEpoch)
                        ).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
                }
            );
        await app.StartAsync();
        await run.Task.WaitAsync(TimeSpan.FromSeconds(10));

        Assert.True(run.Task.IsCompletedSuccessfully);
    }

    [Theory]
    [InlineData("0", "The number settings.Value(\"Retention:Days\", 365) is outside of 1 to 36500.")]
    [InlineData("many", "The setting \"Retention:Days\" in the given settings cannot be read as Int32.")]
    public async Task StopsAppWithUselessSetting(string days, string expected)
    {
        var settings = new GivenSettings(("Retention:Days", days));
        using var app =
            new TestedApp(
                new Cycle(
                    "cleanup",
                    new WishNoting<NewOrder>([])
                        .Taking(() =>
                            new(
                                "Green tea",
                                settings.Value("Retention:Days", 365)
                                    .Ranged(1, 36_500)
                                    .Value()
                            )
                        )
                ).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
            );

        Assert.Equal(
            expected,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData(0, "The use case refused: Unavailable { The database does not answer. }")]
    [InlineData(1, "The use case refused: NoSuch { 7 }")]
    public async Task FailsWithRefusal(int position, string expected) =>
        Assert.Equal(
            expected,
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new OutcomeAtPosition<OneOf<Done, Unavailable, NoSuch<int>>>(
                        new Unavailable("The database does not answer."),
                        new NoSuch<int>(7)
                    ).Taking(() => position)
                        .Value()(CancellationToken.None)
                )
            ).Message
        );

    [Fact]
    public async Task FailsWithSingleRefusal() =>
        Assert.Equal(
            "The use case refused: Conflict { Busy }",
            (
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    new OutcomeAtPosition<Conflict>(new Conflict("Busy"))
                        .Taking(() => 0)
                        .Value()(CancellationToken.None)
                )
            ).Message
        );
}
