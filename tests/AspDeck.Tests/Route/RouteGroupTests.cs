using AspDeck.Ingredient;
using AspDeck.Route;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class RouteGroupTests
{
    [Fact]
    public async Task AnswersUnderItsPath()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(
                    new RouteGroup(
                        "/settings",
                        new Get("/theme", () => "dark"),
                        new Get("/language", () => "German")
                    )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            ["dark", "German"],
            await Task.WhenAll(
                client.GetStringAsync($"{url}/settings/theme"),
                client.GetStringAsync($"{url}/settings/language")
            )
        );
    }

    [Fact]
    public async Task AnswersUnderPathsOfBothGroups()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(
                    new RouteGroup(
                        "/settings",
                        new Get("/theme", () => "dark"),
                        new RouteGroup(
                            "/mail",
                            new Get("/sender", () => "Ada")
                        )
                    )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            "Ada",
            await client.GetStringAsync($"{url}/settings/mail/sender")
        );
    }

    [Fact]
    public async Task FillsParameterOfRouteFromItsPath()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(
                    new RouteGroup(
                        "/orders/{number}",
                        new Get("/lines", ([FromRoute] int number) => $"Lines of order {number}")
                    )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            "Lines of order 7",
            await client.GetStringAsync($"{url}/orders/7/lines")
        );
    }

    [Fact]
    public async Task NamesGroupAndRouteInError()
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new Routes(
                    new RouteGroup(
                        "/settings",
                        new Get("/theme", (NewOrder order) => order.Item)
                    )
                )
            );

        Assert.Contains(
            "In the group /settings: The route GET /theme",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("/orders/{id", "/lines")]
    [InlineData("/orders", "/{id")]
    public async Task RefusesUnreadablePathBeforeStart(string groupPath, string routePath)
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new Routes(
                    new RouteGroup(
                        groupPath,
                        new Get(routePath, () => "Green tea")
                    )
                )
            );

        Assert.Contains(
            $"In the group {groupPath}: ",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task FillsParameterFromPathOfOuterGroup()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(
                    new RouteGroup(
                        "/orders/{number}",
                        new RouteGroup(
                            "/lines",
                            new Get("/price", ([FromRoute] int number) => $"Price of order {number}")
                        )
                    )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            "Price of order 7",
            await client.GetStringAsync($"{url}/orders/7/lines/price")
        );
    }
}
