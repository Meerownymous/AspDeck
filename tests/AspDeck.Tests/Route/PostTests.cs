using System.Net;
using System.Net.Http.Json;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class PostTests
{
    [Fact]
    public async Task TakesBody()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Post(
                        "/orders",
                        (NewOrder order) => $"Ordered {order.Item}"
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.PostAsJsonAsync("/orders", new NewOrder("Green tea"));

        Assert.Equal(
            "Ordered Green tea",
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task AnswersWithAddressOfNewOrder()
    {
        var added = new Order(Guid.NewGuid());
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/orders", (NewOrder _) => TypedResults.Created($"/orders/{added.Id}", added))
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.PostAsJsonAsync("/orders", new NewOrder("Green tea"));

        Assert.Equal(
            (HttpStatusCode.Created, $"/orders/{added.Id}", added),
            (
                response.StatusCode,
                $"{response.Headers.Location}",
                await response.Content.ReadFromJsonAsync<Order>()
            )
        );
    }

    [Fact]
    public async Task TakesAnswer() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Order 7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Post("/orders/{number}",
                            new AsHttpAnswer((int number) => $"Order {number}")
                        )
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Post, "/orders/7"))
        );
}
