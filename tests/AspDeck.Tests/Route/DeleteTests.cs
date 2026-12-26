using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class DeleteTests
{
    [Fact]
    public async Task TakesValueOfPath()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Delete(
                        "/orders/{number}",
                        (int number) => $"Order {number} is gone"
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.DeleteAsync("/orders/7");

        Assert.Equal(
            "Order 7 is gone",
            await response.Content.ReadAsStringAsync()
        );
    }

    [Fact]
    public async Task RefusesRecordBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(new Delete("/orders", (NewOrder order) => order.Item))
            );

        Assert.Contains(
            "DELETE /orders",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
