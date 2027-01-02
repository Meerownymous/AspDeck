using System.Net;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class UnredirectedTests
{
    [Theory]
    [InlineData("GET", "/state", HttpStatusCode.OK)]
    [InlineData("GET", "/State/", HttpStatusCode.OK)]
    [InlineData("GET", "/shop/state", HttpStatusCode.OK)]
    [InlineData("GET", "/shop", HttpStatusCode.OK)]
    [InlineData("GET", "/shop/", HttpStatusCode.OK)]
    [InlineData("POST", "/state", HttpStatusCode.TemporaryRedirect)]
    [InlineData("GET", "/state//", HttpStatusCode.TemporaryRedirect)]
    [InlineData("GET", "//state", HttpStatusCode.TemporaryRedirect)]
    [InlineData("GET", "/state/orders", HttpStatusCode.TemporaryRedirect)]
    [InlineData("GET", "/orders", HttpStatusCode.TemporaryRedirect)]
    public async Task AnswersOverHttp(string method, string path, HttpStatusCode status)
    {
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Https(),
                        new Routes(
                            new Get("/state", () => "Green tea")
                                .Unredirected(),
                            new RouteGroup("/shop",
                                new Unredirected(
                                    new Get("/", () => "Green tea"),
                                    new Get("state", () => "Green tea")
                                )
                            ),
                            new Get("/{**page}", (string page) => page),
                            new Post("/state", () => "Saved")
                        )
                    )
                ).Answer(new HttpRequestMessage(new HttpMethod(method), $"http://shop.example{path}"))
            ).Status
        );
    }

    [Fact]
    public async Task RefusesPathWithParameter()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new RouteGroup("/shop/{id}",
                        new Get("/state", () => "Green tea")
                            .Unredirected()
                    )
                )
            );

        Assert.Contains(
            "/shop/{id}/state is Unredirected, and its path has a parameter.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
