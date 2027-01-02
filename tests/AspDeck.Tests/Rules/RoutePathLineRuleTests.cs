using AspDeck.Snippers;
using Xunit;

namespace AspDeck.Tests.Rules;

public sealed class RoutePathLineRuleTests
{
    [Theory]
    [InlineData("new Get(\n\"/orders\",\n() => 1)", "\"/orders\"")]
    [InlineData("new Get(\n\"/orders\"\n)", "\"/orders\"")]
    [InlineData("new Get(\n\"/orders\", () => 1)", "\"/orders\"")]
    [InlineData("new Post(\n\"/orders\",\n() => 1)", "\"/orders\"")]
    [InlineData("new Put(\n\"/orders\",\n() => 1)", "\"/orders\"")]
    [InlineData("new Patch(\n\"/orders\",\n() => 1)", "\"/orders\"")]
    [InlineData("new Delete(\n\"/orders\",\n() => 1)", "\"/orders\"")]
    [InlineData("new RouteGroup(\n\"/orders\",\nnew Get(\"/\", () => 1))", "\"/orders\"")]
    [InlineData("new RouteGroup(\"/orders\",\nnew Get(\n\"/\",\n() => 1))", "\"/\"")]
    [InlineData("new Get(\nPaths.SHOP,\n() => 1)", "Paths.SHOP")]
    [InlineData("new Get(\n$\"{Paths.SHOP}/orders\",\n() => 1)", "$\"{Paths.SHOP}/orders\"")]
    [InlineData("new Get(\npattern: \"/orders\",\nanswer: () => 1)", "\"/orders\"")]
    [InlineData("((Func<Get>)(() => new(\n\"/orders\",\n() => 1)))()", "\"/orders\"")]
    public void ReportsPathBelowItsRoute(string route, string path) =>
        Assert.Equal(
            [$"The path {path} stands below its route. Write it on the line where the route begins, and the answer below."],
            new ReportedMessages(
                new RoutePathLineRule(),
                new RouteCode(route, "public static class Paths { public const string SHOP = \"/shop\"; }")
            )
        );

    [Theory]
    [InlineData("new Get(\"/orders\", () => 1)")]
    [InlineData("new Get(\"/orders\", () => 1)\n.Limited(10, TimeSpan.FromMinutes(1))")]
    [InlineData("new Get(\"/orders\",\n() => 1\n)")]
    [InlineData("new Get(\"/orders\", () =>\n1\n)")]
    [InlineData("new Get(Paths.SHOP,\n() => 1\n)")]
    [InlineData("new Get($\"{Paths.SHOP}/orders\",\n() => 1\n)")]
    [InlineData("new RouteGroup(\"/orders\",\nnew Get(\"/\", () => 1),\nnew Get(\"/first\", () => 1)\n)")]
    [InlineData("new Get(\nanswer: () => 1,\npattern: \"/orders\"\n)")]
    [InlineData("new HttpMethodRoute(\n\"HEAD\",\n\"/orders\",\n() => 1\n)")]
    public void PassesOtherLayouts(string route) =>
        Assert.Empty(
            new ReportedMessages(
                new RoutePathLineRule(),
                new RouteCode(route, "public static class Paths { public const string SHOP = \"/shop\"; }")
            )
        );
}
