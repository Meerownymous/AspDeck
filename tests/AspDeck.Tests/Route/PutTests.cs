using System.Net;
using System.Net.Http.Json;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class PutTests
{
    [Fact]
    public async Task TakesValueOfPathAndBody()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Put(
                        "/orders/{number}",
                        (int number, NewOrder order) => $"Order {number} is {order.Item}"
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.PutAsJsonAsync("/orders/7", new NewOrder("Green tea"));

        Assert.Equal(
            "Order 7 is Green tea",
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task TakesAnswer() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Order 7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Put("/orders/{number}",
                            new AsHttpAnswer((int number) => $"Order {number}")
                        )
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Put, "/orders/7"))
        );
}
