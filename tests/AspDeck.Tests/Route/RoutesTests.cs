using AspDeck.Ingredient;
using AspDeck.Route;
using Microsoft.AspNetCore.Mvc;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class RoutesTests
{
    [Fact]
    public async Task AnswersFromSeveralRoutes()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(new Get("/orders", () => "orders")),
                new Routes(new Get("/invoices", () => "invoices"))
            );
        await app.StartAsync();

        Assert.Equal(
            ["orders", "invoices"],
            await Task.WhenAll(
                client.GetStringAsync($"{url}/orders"),
                client.GetStringAsync($"{url}/invoices")
            )
        );
    }

    [Fact]
    public async Task RefusesRepeatedParameterBeforeStart()
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new Routes(
                    new RouteGroup(
                        "/orders/{id}",
                        new RouteGroup(
                            "/lines",
                            new Get("/{id}", (int id) => id)
                        )
                    )
                )
            );

        Assert.Contains(
            "/orders/{id}/lines/{id}",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesParameterMissingInPath()
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new Routes(
                    new RouteGroup(
                        "/orders",
                        new Get("/lines", ([FromRoute] int number) => number)
                    )
                )
            );

        Assert.Contains(
            "'number'",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
