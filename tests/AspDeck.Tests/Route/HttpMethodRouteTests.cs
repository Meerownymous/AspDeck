using AspDeck.Ingredient;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class HttpMethodRouteTests
{
    [Fact]
    public async Task TakesValueOfGroupPath()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new AsIngredient(
                    Place.Routes,
                    webApp =>
                        new HttpMethodRoute("GET", "/lines", ([FromRoute] int number) => $"Lines of order {number}")
                            .Map(
                                webApp.MapGroup("/orders/{number}")
                            )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            "Lines of order 7",
            await client.GetStringAsync($"{url}/orders/7/lines")
        );
    }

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
