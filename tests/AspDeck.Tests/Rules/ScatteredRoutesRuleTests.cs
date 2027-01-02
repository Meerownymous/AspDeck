using AspDeck.Snippers;
using Xunit;

namespace AspDeck.Tests.Rules;

public sealed class ScatteredRoutesRuleTests
{
    [Theory]
    [InlineData("new JoinedRoute(new Get(\"/teas\", () => 1), new Post(\"/teas/new\", () => 1))", 2, "teas")]
    [InlineData("new JoinedRoute(new Get(\"/teas\", () => 1), new Get(\"/cups\", () => 1), new Get(\"/Teas/\", () => 1), new Get(\"teas/green\", () => 1))", 3, "teas")]
    [InlineData("new JoinedRoute(new Get(Names.TEAS, () => 1), new Get($\"{Names.TEAS}/green\", () => 1))", 2, "teas")]
    [InlineData("new JoinedRoute(new Closed(login, new Get(\"/teas\", () => 1)), new Closed(login, new Get(\"/teas/new\", () => 1)))", 2, "teas")]
    [InlineData("new JoinedRoute(new Get(\"/teas\", () => 1).Limited(1, TimeSpan.FromDays(1)), new Get(\"/teas/new\", () => 1))", 2, "teas")]
    [InlineData("new JoinedRoute(new RouteGroup(\"/teas\", new Get(\"/\", () => 1)), new Get(\"/teas/new\", () => 1))", 2, "teas")]
    [InlineData("new RouteGroup(\"/teas\", new Get(\"/green\", () => 1), new Get(\"/green/old\", () => 1))", 2, "green")]
    [InlineData("new RouteGroup(\"/teas/{id}\", new Get(\"/cups\", () => 1), new Get(\"/cups/old\", () => 1))", 2, "cups")]
    [InlineData("new Closed(login, new Get(\"/cups\", () => 1), new Get(\"/teas\", () => 1), new Get(\"/teas/new\", () => 1))", 2, "teas")]
    [InlineData("new JoinedRoute(new TeaRoutes(), new Get(\"/teas/new\", () => 1))", 2, "teas")]
    [InlineData("new JoinedRoute(new Closed(login, new TeaRoutes()), new Closed(login, new TeaRoutes()))", 2, "teas")]
    [InlineData("new JoinedRoute(new LoopingRoutes(), new Get(\"/teas\", () => 1), new Get(\"/teas/new\", () => 1))", 2, "teas")]
    public void ReportsSharedPart(string route, int routes, string part) =>
        Assert.Equal(
            [$"{routes} routes begin with '/{part}'. Put them into one RouteGroup(\"/{part}\", …)."],
            new ReportedMessages(
                new ScatteredRoutesRule(),
                new TeaRouteCode(route)
            )
        );

    [Theory]
    [InlineData("new JoinedRoute(new Get(\"/teas\", () => 1), new Get(\"/cups\", () => 1))")]
    [InlineData("new JoinedRoute(new Get(\"/\", () => 1), new Post(\"/\", () => 1))")]
    [InlineData("new JoinedRoute(new Get(\"/{id}/cups\", () => 1), new Get(\"/{id}/teas\", () => 1))")]
    [InlineData("new JoinedRoute(new Get(unknown, () => 1), new Get(unknown, () => 1))")]
    [InlineData("new JoinedRoute(new Get($\"/teas/{unknown}\", () => 1), new Get(\"/teas\", () => 1))")]
    [InlineData("new RouteGroup(\"/teas\", new Get(\"/\", () => 1), new Get(\"/new\", () => 1))")]
    [InlineData("new JoinedRoute(new RouteGroup(\"/teas\", new Get(\"/new\", () => 1)), new RouteGroup(\"/cups\", new Get(\"/new\", () => 1)))")]
    [InlineData("new JoinedRoute(new Limited(1, TimeSpan.FromDays(1), new Get(\"/teas\", () => 1), new Get(\"/cups\", () => 1)), new Get(\"/teas/new\", () => 1))")]
    [InlineData("new JoinedRoute(new Closed(login, new Get(\"/teas\", () => 1), new UnknownRoute()), new Get(\"/teas/new\", () => 1))")]
    [InlineData("new JoinedRoute(new RouteGroup(\"/teas\", new UnknownRoute()), new Get(\"/teas/new\", () => 1))")]
    [InlineData("unknown.Length > 0 ? new Get(\"/teas\", () => 1) : new Get(\"/teas/new\", () => 1)")]
    [InlineData("new JoinedRoute(new PathRoute(\"/teas\"), new PathRoute(\"/teas\"))")]
    public void PassesOtherRoutes(string route) =>
        Assert.Empty(
            new ReportedMessages(
                new ScatteredRoutesRule(),
                new TeaRouteCode(route)
            )
        );
}
