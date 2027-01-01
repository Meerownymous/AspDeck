using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.OpenApi;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class RangedRequestValueTests
{
    [Theory]
    [InlineData("days", HttpStatusCode.OK)]
    [InlineData("days?days=1", HttpStatusCode.OK)]
    [InlineData("days?days=36500", HttpStatusCode.OK)]
    [InlineData("days?days=0", HttpStatusCode.BadRequest)]
    [InlineData("days?days=36501", HttpStatusCode.BadRequest)]
    [InlineData("days?days=tea", HttpStatusCode.BadRequest)]
    [InlineData("shelf/9", HttpStatusCode.OK)]
    [InlineData("shelf/10", HttpStatusCode.BadRequest)]
    [InlineData("shelf/tea", HttpStatusCode.BadRequest)]
    public async Task RefusesNumberOutsideOfRange(string path, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new HostAnswers(new TestedApp(new Routes(new QueryEchoRoutes())))
                    .Answer($"/method/{path}")
            ).Status
        );

    [Theory]
    [InlineData("days?days=0", """{"days":["The field days must be between 1 and 36500."]}""")]
    [InlineData("shelf/10", """{"shelf":["The field shelf must be between 1 and 9."]}""")]
    [InlineData("shelves?from=3&to=12", """{"to":["The field to must be between 1 and 9."]}""")]
    public async Task NamesLimitsToClient(string path, string errors) =>
        Assert.EndsWith(
            $"\"status\":400,\"errors\":{errors}}}",
            (
                await new HostAnswers(new TestedApp(new Routes(new QueryEchoRoutes())))
                    .Answer($"/method/{path}")
            ).Body
        );

    [Fact]
    public async Task TakesEndOfDecimalRange() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "1.5"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/price")
                            .Taking(
                                new QueryValue<decimal>("price", 1)
                                    .Ranged(0.5m, 1.5m)
                            ).Responding(price => price, new Ok200())
                    )
                )
            ).Answer("/price?price=1.5")
        );

    [Theory]
    [InlineData("/function/days", "/method/days")]
    [InlineData("/function/shelf/{shelf}", "/method/shelf/{shelf}")]
    public async Task IsDescribedAsParameterOfFunction(string function, string method)
    {
        var expected =
            await new DescriptionAnswers(
                new QueryEchoRoutes(),
                "paths",
                function,
                "get",
                "parameters"
            ).Answer("/openapi.json");

        Assert.Equal(
            expected,
            await new DescriptionAnswers(
                new QueryEchoRoutes(),
                "paths",
                method,
                "get",
                "parameters"
            ).Answer("/openapi.json")
        );
    }

    [Fact]
    public async Task ShowsDefaultAndRangeInDescription() =>
        Assert.Contains(
            """"maximum":36500,"minimum":1"""",
            (
                await new DescriptionAnswers(
                    new QueryEchoRoutes(),
                    "paths",
                    "/method/days",
                    "get",
                    "parameters"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData(0, 1, 9)]
    [InlineData(7, 9, 1)]
    public async Task RefusesUselessRangeBeforeStart(int fallback, int min, int max)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/days")
                        .Taking(
                            new QueryValue<int>("days", fallback)
                                .Ranged(min, max)
                        ).Responding(days => days, new Ok200())
                )
            );

        Assert.StartsWith(
            "The route GET /days cannot be built.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
