using AspDeck.OpenApi;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Login;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class GroupedRoutesTests
{
    [Theory]
    [InlineData("GET", "/orders", "ada:green tea")]
    [InlineData("GET", "/orders", "bob:black tea")]
    [InlineData("GET", "/orders/", "ada:green tea")]
    [InlineData("GET", "/ORDERS", "ada:green tea")]
    [InlineData("GET", "/orders?size=3", "ada:green tea")]
    [InlineData("HEAD", "/orders", "ada:green tea")]
    [InlineData("OPTIONS", "/orders", "ada:green tea")]
    [InlineData("DELETE", "/orders", "ada:green tea")]
    [InlineData("GET", "/orders//", "ada:green tea")]
    [InlineData("GET", "//orders", "ada:green tea")]
    [InlineData("POST", "/orders/lines", "bob:black tea")]
    [InlineData("POST", "/orders/lines", "ada:green tea")]
    [InlineData("HEAD", "/orders/lines", "bob:black tea")]
    [InlineData("GET", "/orders/lines", "bob:black tea")]
    [InlineData("GET", "/orders/7", "ada:green tea")]
    [InlineData("GET", "/orders/unknown", "ada:green tea")]
    [InlineData("GET", "/orders/lines/unknown", "bob:black tea")]
    [InlineData("GET", "/openapi.json", "ada:green tea")]
    public async Task AnswersLikeSingleRoutes(string method, string path, string client)
    {
        var orders = "/orders";
        var single =
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new OpenApiRoute(),
                        new Closed(
                            new GivenClientLogin("ada", "green tea"),
                            new Get(orders, (int size = 1) => $"{size} orders"),
                            new Get($"{orders}/{{number:int}}", (int number) => number)
                        ).Described(),
                        new Closed(
                            new GivenClientLogin("bob", "black tea"),
                            new Post($"{orders}/lines", () => "a line")
                        ).Described()
                    )
                )
            ).Answer(
                new BasicAuthRequestScalar(method, path, client)
                    .Value()
            );

        Assert.Equal(
            single,
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new OpenApiRoute(),
                        new RouteGroup("/orders",
                            new Closed(
                                new GivenClientLogin("ada", "green tea"),
                                new Get("/", (int size = 1) => $"{size} orders"),
                                new Get("/{number:int}", (int number) => number)
                            ).Described(),
                            new Closed(
                                new GivenClientLogin("bob", "black tea"),
                                new Post("/lines", () => "a line")
                            ).Described()
                        )
                    )
                )
            ).Answer(
                new BasicAuthRequestScalar(method, path, client)
                    .Value()
            )
        );
    }
}
