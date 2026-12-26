using AspDeck.Ingredient;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class RoutesTests
{
    [Fact]
    public async Task AnswersFromSeveralRoutes()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(new Get("/orders", () => "orders")),
                new Routes(new Get("/invoices", () => "invoices"))
            );
        await app.StartAsync();

        Assert.Equal(
            ["orders", "invoices"],
            await Task.WhenAll(
                client.GetStringAsync($"{url}/orders"),
                client.GetStringAsync($"{url}/invoices")
            )
        );
    }
}
