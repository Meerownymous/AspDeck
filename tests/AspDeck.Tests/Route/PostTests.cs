using System.Net.Http.Json;
using AspDeck.Ingredient;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class PostTests
{
    [Fact]
    public async Task ReadsBody()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(
                    new Post(
                        "/orders",
                        (NewOrder order) => $"Ordered {order.Item}"
                    )
                )
            );
        await app.StartAsync();
        using var response = await client.PostAsJsonAsync($"{url}/orders", new NewOrder("Green tea"));

        Assert.Equal(
            "Ordered Green tea",
            await response.Content.ReadAsStringAsync()
        );
    }
}
