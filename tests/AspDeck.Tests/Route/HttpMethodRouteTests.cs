using AspDeck.Ingredient;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class HttpMethodRouteTests
{
    [Theory]
    [InlineData("GET")]
    [InlineData("DELETE")]
    [InlineData("HEAD")]
    [InlineData("OPTIONS")]
    [InlineData("TRACE")]
    [InlineData("CONNECT")]
    public async Task RefusesRecordWithoutBody(string method)
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new Routes(new HttpMethodRoute(method, "/orders", (NewOrder order) => order.Item))
            );

        Assert.Contains(
            $"{method} /orders",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task NamesRouteOfUnsupportedFunction()
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new Routes(new HttpMethodRoute("GET", "/orders", (ref int number) => number))
            );

        Assert.Contains(
            "GET /orders",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
