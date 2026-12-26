using System.Net.Http.Json;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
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
}
