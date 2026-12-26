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
        using var app =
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
            );
        await app.StartAsync();
        using var client = app.GetTestClient();

        Assert.Equal(
            "Order 7",
            await client.GetStringAsync("/orders/7")
        );
    }

    [Fact]
    public async Task RefusesOtherMethods()
    {
        using var app =
            new TestedApp(
                new Routes(new Get("/hello", () => "Hello!"))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.DeleteAsync("/hello");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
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
