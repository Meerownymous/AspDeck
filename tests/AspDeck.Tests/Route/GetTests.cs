using System.Net;
using System.Net.Http.Json;
using AspDeck.Ingredient;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class GetTests
{
    [Fact]
    public async Task TakesValueOfPath()
    {
        var url = new UnusedUrl()
            .Str();
        var orderId = Guid.NewGuid();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(
                    new Get(
                        "/orders/{id}",
                        (Guid id) => new Order(id)
                    )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            new Order(orderId),
            await client.GetFromJsonAsync<Order>($"{url}/orders/{orderId}")
        );
    }

    [Fact]
    public async Task AwaitsAnswer()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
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

        Assert.Equal(
            "Order 7",
            await client.GetStringAsync($"{url}/orders/7")
        );
    }

    [Fact]
    public async Task RefusesOtherMethods()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(new Get("/hello", () => "Hello!"))
            );
        await app.StartAsync();
        using var response = await client.DeleteAsync($"{url}/hello");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, response.StatusCode);
    }

    [Fact]
    public async Task RefusesRecordBeforeStart()
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new Routes(new Get("/orders", (NewOrder order) => order.Item))
            );

        Assert.Contains(
            "GET /orders",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
