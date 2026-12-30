using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Http;
using AspDeck.Tests.Todos;
using Microsoft.AspNetCore.Mvc;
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
            new TestedApp(
                new Routes(new HttpMethodRoute(method, "/orders", (NewOrder order) => order.Item))
            );

        Assert.Contains(
            $"{method} /orders",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    public async Task RefusesRouteWithoutAnswer(string method)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Dictionary<string, IRoute>
                    {
                        ["GET"] = new Get("/orders"),
                        ["POST"] = new Post("/orders"),
                        ["PUT"] = new Put("/orders"),
                        ["PATCH"] = new Patch("/orders"),
                        ["DELETE"] = new Delete("/orders")
                    }[method]
                )
            );

        Assert.Equal(
            $"The route {method} /orders has no answer. "
            + "Hand it a function, or name a method with .Taking(…).Responding(…).",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task NamesRouteOfUnsupportedFunction()
    {
        using var app =
            new TestedApp(
                new Routes(new HttpMethodRoute("GET", "/orders", (ref int number) => number))
            );

        Assert.Contains(
            "GET /orders",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("function")]
    [InlineData("configuration")]
    [InlineData("convention")]
    [InlineData("last convention")]
    [InlineData("filter")]
    public async Task NamesRouteOfFailingAnswer(string moment)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new HttpMethodRoute("GET", "/orders", new FailingHttpAnswer(moment))
                )
            );

        Assert.Equal(
            $"The route GET /orders cannot be built. The {moment} fails.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task NamesWholePathOfFailingAnswer()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new RouteGroup("/shop",
                        new HttpMethodRoute("GET", "/orders", new FailingHttpAnswer("convention"))
                    )
                )
            );

        Assert.StartsWith(
            "The route GET /shop/orders cannot be built.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task NamesRouteOfUnfillableAnswer()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new HttpMethodRoute("GET", "/orders", new AsHttpAnswer((NewOrder order) => order.Item))
                )
            );

        Assert.StartsWith(
            "The route GET /orders cannot be built.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task AsksAnswerOnce()
    {
        var asks = 0;
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new HttpMethodRoute(
                        "GET",
                        "/orders",
                        new AskNotingHttpAnswer(() => asks++)
                    )
                )
            )
        ).Answer("/orders");

        Assert.Equal(1, asks);
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("DELETE")]
    public async Task ReadsBodyMarkedByFunction(string method) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, """{"title":"Buy tea"}"""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new HttpMethodRoute(method, "/todos", ([FromBody] NewTodo todo) => todo)
                    )
                )
            ).Answer(
                new HttpRequestMessage(new HttpMethod(method), "/todos")
                {
                    Content = new StringContent("""{"title":"Buy tea"}""", null, "application/json")
                }
            )
        );
}
