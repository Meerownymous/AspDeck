using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class RoutesTests
{

    [Fact]
    public async Task RefusesSecondOneBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(new Get("/orders", () => "orders")),
                new Routes(new Get("/invoices", () => "invoices"))
            );

        Assert.Contains(
            "Routes, Routes",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesRepeatedParameterBeforeStart()
    {
        using var app =
            new TestedApp(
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
            new TestedApp(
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
