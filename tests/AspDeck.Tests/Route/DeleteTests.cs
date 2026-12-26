using AspDeck.Ingredient;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class DeleteTests
{
    [Fact]
    public async Task TakesValueOfPath()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(
                    new Delete(
                        "/orders/{number}",
                        (int number) => $"Order {number} is gone"
                    )
                )
            );
        await app.StartAsync();
        using var response = await client.DeleteAsync($"{url}/orders/7");

        Assert.Equal(
            "Order 7 is gone",
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task RefusesRecordBeforeStart()
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new Routes(new Delete("/orders", (NewOrder order) => order.Item))
            );

        Assert.Contains(
            "DELETE /orders",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
