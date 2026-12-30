using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Login;
using Microsoft.AspNetCore.Builder;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class RouteCheckTests
{
    [Theory]
    [InlineData("behind the routes")]
    [InlineData("ahead of the routes")]
    public async Task RefusesPathOfLoginBesideRoutes(string place)
    {
        var routes =
            new Routes(
                new Closed(
                    new RoleGivingCookieLogin(),
                    new Get("/orders", () => "Green tea")
                )
            );
        var cookie = new AsIngredient(Place.Routes, webApp => webApp.MapGet("/cookie", () => "Chocolate"));
        using var app =
            place == "behind the routes"
                ? new TestedApp(routes, cookie)
                : new TestedApp(cookie, routes);

        Assert.Contains(
            "The route GET /cookie belongs to a login",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
