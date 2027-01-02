using AspDeck.Ingredient;
using AspDeck.Testing;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class TurnTakingWorkTests
{
    [Fact]
    public async Task RefusesSecondCycleOfName()
    {
        var turns = new RamTurns();
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1)
                ).WithTurns(turns)
                    .Doing(() => { }),
                new Cycle("reminders")
                    .DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc)
                    .WithTurns(turns)
                    .Doing(() => { })
            );

        Assert.Equal(
            "The cycle reminders has the turn \"reminders\", and so does other work in this app. They would stop each other "
            + "from working. Give each a name of its own.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("mails")]
    [InlineData("jobs mails")]
    public async Task RefusesSecondOwnerOfTurnOfJobs(string name)
    {
        var turns = new RamTurns();
        using var app =
            new TestedApp(
                new Jobs<string>("mails", new RamBacklog<string>())
                    .WithTurns(turns)
                    .Doing(_ => { }),
                name == "mails"
                    ? new Jobs<int>(name, new RamBacklog<int>())
                        .WithTurns(turns)
                        .Doing(_ => { })
                    : new Cycle(
                        name,
                        TimeSpan.FromDays(1)
                    ).WithTurns(turns)
                        .Doing(() => { })
            );

        Assert.Contains(
            "has the turn \"jobs mails\", and so does other work in this app.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task TakesCycleAndJobsOfOneName()
    {
        var turns = new RamTurns();
        using var app =
            new TestedApp(
                new Cycle(
                    "mails",
                    TimeSpan.FromDays(1)
                ).WithTurns(turns)
                    .Doing(() => { }),
                new Jobs<string>("mails", new RamBacklog<string>())
                    .WithTurns(turns)
                    .Doing(_ => { })
            );

        Assert.Empty(
            new[] { await Record.ExceptionAsync(() => app.StartAsync()) }
                .OfType<Exception>()
        );
    }

    [Fact]
    public async Task TakesSecondCycleOfNameWithoutTurns()
    {
        using var app =
            new TestedApp(
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1)
                ).WithTurns(new RamTurns())
                    .Doing(() => { }),
                new Cycle(
                    "reminders",
                    TimeSpan.FromDays(1)
                ).Doing(() => { })
            );

        Assert.Empty(
            new[] { await Record.ExceptionAsync(() => app.StartAsync()) }
                .OfType<Exception>()
        );
    }
}
