using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class RouteGroupTests
{
    [Fact]
    public async Task AnswersUnderItsPath()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new RouteGroup(
                        "/settings",
                        new Get("/theme", () => "dark"),
                        new Get("/language", () => "German")
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();

        Assert.Equal(
            ["dark", "German"],
            await Task.WhenAll(
                client.GetStringAsync("/settings/theme"),
                client.GetStringAsync("/settings/language")
            )
        );
    }

    [Fact]
    public async Task AnswersUnderPathsOfBothGroups()
    {
        using var app =
            new TestedApp(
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
        using var client = app.GetTestClient();

        Assert.Equal(
            "Ada",
            await client.GetStringAsync("/settings/mail/sender")
        );
    }

    [Fact]
    public async Task FillsParameterOfRouteFromItsPath()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new RouteGroup(
                        "/orders/{number}",
                        new Get("/lines", ([FromRoute] int number) => $"Lines of order {number}")
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();

        Assert.Equal(
            "Lines of order 7",
            await client.GetStringAsync("/orders/7/lines")
        );
    }

    [Fact]
    public async Task NamesGroupAndRouteInError()
    {
        using var app =
            new TestedApp(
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
            new TestedApp(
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
        using var app =
            new TestedApp(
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
        using var client = app.GetTestClient();

        Assert.Equal(
            "Price of order 7",
            await client.GetStringAsync("/orders/7/lines/price")
        );
    }
}
