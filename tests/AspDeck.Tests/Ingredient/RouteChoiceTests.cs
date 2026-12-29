using System.Net;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class RouteChoiceTests
{
    [Fact]
    public async Task FollowsPathChangedBeforeFiles() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new Get("/orders", () => "Green tea")),
                    new AsIngredient(
                        Place.BeforeFiles,
                        app => app.Use((context, next) =>
                        {
                            context.Request.Path = "/orders";
                            return next(context);
                        })
                    )
                )
            ).Answer("/old-orders")
        );

    [Fact]
    public async Task ShowsRouteBeforeLogin() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "HTTP: GET /orders"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new Get("/orders", () => "Green tea")),
                    new AsIngredient(
                        Place.BeforeLogin,
                        app => app.Run(context =>
                            context.Response.WriteAsync($"{context.GetEndpoint()}")
                        )
                    )
                )
            ).Answer("/orders")
        );
}
