using AspDeck.Snippers;
using Xunit;

namespace AspDeck.Tests.Rules;

public sealed class BusyLambdaRuleTests
{
    [Theory]
    [InlineData("days => days > 9 ? new(TimeSpan.Zero) : new(TimeSpan.FromDays(days))")]
    [InlineData("days => new(days switch { 1 => TimeSpan.Zero, _ => TimeSpan.FromDays(days) })")]
    [InlineData("days => new(days > 9 && days < 20 ? TimeSpan.Zero : TimeSpan.MaxValue)")]
    public void ReportsDecision(string wish) =>
        Assert.Equal(
            ["This lambda makes a decision. Put that into the use case, and only fill its wish here."],
            new ReportedMessages(
                new BusyLambdaRule(),
                new AppCode($"new Routes(new Get(\"/\", counting.Taking(new QueryValue<int>(\"days\", 1), {wish})))")
            )
        );

    [Theory]
    [InlineData("new Routes(new Get(\"/\", counting.Taking(new QueryValue<int>(\"days\", 1), days => { var span = TimeSpan.FromDays(days); return new(span); })))")]
    [InlineData("new Cycle(\"count\", clock).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc).Doing(counting.Taking(() => { return new(TimeSpan.Zero); }))")]
    [InlineData("new Jobs<int>(\"count\", numbers).Doing(counting.Taking((int days) => { return new(TimeSpan.FromDays(days)); }))")]
    public void ReportsBlock(string part) =>
        Assert.Equal(
            ["This lambda has a block of statements. Put that into the use case, and only fill its wish here."],
            new ReportedMessages(
                new BusyLambdaRule(),
                new AppCode(part)
            )
        );

    [Theory]
    [InlineData("new Routes(new Get(\"/\", () => memory.Recall().Count(\"orders\")))")]
    [InlineData("new Routes(new Get(\"/\", async () => await memory.Count(\"orders\") + 1))")]
    public void ReportsQuery(string part) =>
        Assert.Equal(
            ["This lambda asks the memory. Put that into the use case, and only fill its wish here."],
            new ReportedMessages(
                new BusyLambdaRule(),
                new AppCode(part)
            )
        );

    [Theory]
    [InlineData("new Routes(new Get(\"/\", counting.Taking(new QueryValue<int>(\"days\", 1), days => new(TimeSpan.FromDays(days)))))")]
    [InlineData("new Cycle(\"count\", clock).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc).Doing(counting.Taking(() => new(TimeSpan.FromDays(settings.Value(\"Days\", 1).Ranged(1, 9).Value()))))")]
    [InlineData("new Routes(new Get(\"/\", counting.Taking(new QueryValue<int>(\"days\", 1), days => new(TimeSpan.FromDays(days))).Responding(count => count > 0 ? Results.Ok(count) : Results.NotFound())))")]
    [InlineData("new Jobs<int>(\"count\", numbers).Doing(counting.Taking((int days) => new(TimeSpan.FromDays(days))))")]
    [InlineData("new Routes(new Get(\"/\", () => \"Hello\"))")]
    [InlineData("new Routes(new Get(\"/\", (int id) => id > 0 ? orders.Count(id) : 0))")]
    [InlineData("new Routes(new Get(\"/\", async (int id) => { var found = await orders.Found(id); return found; }))")]
    [InlineData("new LazyIngredient(() => { var url = settings.Value(\"Url\"); return new Url(url); })")]
    public void PassesFilledWishAndPlainCode(string part) =>
        Assert.Empty(
            new ReportedMessages(
                new BusyLambdaRule(),
                new AppCode(part)
            )
        );
}
