using System.Net;
using System.Net.Http.Json;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class GetTests
{
    [Fact]
    public async Task TakesValueOfPath()
    {
        var orderId = Guid.NewGuid();
        using var app =
            new TestedApp(
                new Routes(
                    new Get(
                        "/orders/{id}",
                        (Guid id) => new Order(id)
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();

        Assert.Equal(
            new Order(orderId),
            await client.GetFromJsonAsync<Order>($"/orders/{orderId}")
        );
    }

    [Fact]
    public async Task AwaitsAnswer()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Order 7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get(
                            "/orders/{number}",
                            async (int number) =>
                            {
                                await Task.Yield();
                                return $"Order {number}";
                            }
                        )
                    )
                )
            ).Answer("/orders/7")
        );
    }

    [Fact]
    public async Task RefusesOtherMethods()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.MethodNotAllowed, ""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new Get("/hello", () => "Hello!"))
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Delete, "/hello"))
        );
    }

    [Fact]
    public async Task RefusesRecordBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(new Get("/orders", (NewOrder order) => order.Item))
            );

        Assert.Contains(
            "GET /orders",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
