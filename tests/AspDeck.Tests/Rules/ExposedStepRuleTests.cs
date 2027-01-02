using AspDeck.Snippers;
using Xunit;

namespace AspDeck.Tests.Rules;

public sealed class ExposedStepRuleTests
{
    [Theory]
    [InlineData("new Routes(new Get(\"/\", new Doubling().Extended(new Unextending()).Taking(new QueryValue<int>(\"id\", 1))))", "Extended")]
    [InlineData("new Routes(new Get(\"/\", (int id) => new AsSeed<int>(id).Craft(new Doubled()).Craft(new Doubled())))", "Craft")]
    [InlineData("new Routes(new Get(\"/\", (int id) => orders.Count(new Doubled())))", "Doubled")]
    [InlineData("new Routes(new RouteGroup(\"/a\", new Get(\"/\", (int id) => new Doubling().Yield(id))))", "Yield")]
    [InlineData("new LazyIngredient(() => { var span = TimeSpan.FromDays(1); return new Cycle(\"count\", clock).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc).Doing(cancel => counting.Yield(new(span), cancel)); })", "Yield")]
    public void ReportsStep(string part, string name) =>
        Assert.Equal(
            [$"'{name}' shows how a use case works. Put it into a use case, and hand that over with .Taking(…)."],
            new ReportedMessages(
                new ExposedStepRule(),
                new AppCode(part)
            )
        );

    [Theory]
    [InlineData("new Routes(new Get(\"/\", new Doubling().Taking(new QueryValue<int>(\"id\", 1))))")]
    [InlineData("new Routes(new Get(\"/\", counting.Taking(new QueryValue<int>(\"days\", 1), days => new(TimeSpan.FromDays(days))).Responding(new Ok200())))")]
    [InlineData("new Cycle(\"count\", clock).DailyAt(new TimeOnly(3, 0), TimeZoneInfo.Utc).Doing(counting.Taking(() => new(TimeSpan.FromDays(settings.Value(\"Days\", 1).Ranged(1, 9).Value()))))")]
    [InlineData("new Cycle(\"tidy\", TimeSpan.FromDays(1)).Doing(tidying)")]
    [InlineData("new Cycle(\"tidy\", TimeSpan.FromDays(1)).Doing(new Tidying())")]
    [InlineData("new Routes(new Get(\"/\", new Tidying()).Unredirected().Unlimited())")]
    [InlineData("new Jobs<int>(\"numbers\", numbers).Doing(new Doubling().Taking((int number) => number))")]
    [InlineData("new Routes(new Get(\"/\", () => \"Hello\"))")]
    [InlineData("new Routes(new Get(\"/\", (int id) => orders.Found(id)))")]
    public void PassesUseCaseAndPlainCode(string part) =>
        Assert.Empty(
            new ReportedMessages(
                new ExposedStepRule(),
                new AppCode(part)
            )
        );

    [Fact]
    public void ReportsStepInRouteClass() =>
        Assert.Single(
            new ReportedMessages(
                new ExposedStepRule(),
                new RouteCode(
                    "new NumberRoutes()",
                    """
                    public sealed class NumberRoutes() : RouteEnvelope(
                        new Get("/", (int id) => global::Eluvion.UseCase.UseCaseSmarts.Yield(new Same(), id))
                    );

                    public sealed class Same() : global::Eluvion.UseCase.UseCaseEnvelope<int, int>(number => number);
                    """
                )
            )
        );

    [Fact]
    public void PassesChainInUseCase() =>
        Assert.Empty(
            new ReportedMessages(
                new ExposedStepRule(),
                new AppCode("new Url(\"http://localhost\")")
            )
        );
}
