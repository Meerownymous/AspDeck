using System.Net.Http.Json;
using AspDeck.Ingredient;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class PatchTests
{
    [Fact]
    public async Task TakesValueOfPathAndBody()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(
                    new Patch(
                        "/orders/{number}",
                        (int number, NewOrder order) => $"Order {number} is {order.Item}"
                    )
                )
            );
        await app.StartAsync();
        using var response = await client.PatchAsJsonAsync($"{url}/orders/7", new NewOrder("Green tea"));

        Assert.Equal(
            "Order 7 is Green tea",
            await response.Content.ReadAsStringAsync()
        );
    }
}
