using AspDeck.Eluvion;
using AspDeck.Ingredient;
using AspDeck.Setting;
using AspDeck.Testing;
using Eluvion.Craft;
using Eluvion.Seed;
using Eluvion.UseCase;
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
            new AsUseCase<TaskCompletionSource, bool>(wish =>
                wish.Craft(new AsCraft<TaskCompletionSource, bool>(awaited => awaited.TrySetResult()))
            ).Taking(() => run);
        using var app =
            new TestedApp(
                form switch
                {
                    "pause" =>
                        new Cycle(
                            "check",
                            TimeSpan.FromDays(1)
                        ).Doing(work),
                    "pause and clock" =>
                        new Cycle(
                            "check",
                            TimeSpan.FromDays(1),
                            TimeProvider.System
                        ).Doing(work),
                    _ =>
                        new Cycle(
                            "check",
                            new JumpingClock(DateTimeOffset.UnixEpoch)
                        ).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
                            .Doing(work)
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
                new Cycle("cleanup")
                    .DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
                    .Doing(
                        new WishNoting<NewOrder>([])
                            .Taking(() =>
                                new(
                                    "Green tea",
                                    settings.Value("Retention:Days", 365)
                                        .Ranged(1, 36_500)
                                        .Value()
                                )
                            )
                    )
            );

        Assert.Equal(
            expected,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

}
