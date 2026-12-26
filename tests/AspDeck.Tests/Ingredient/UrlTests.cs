using AspDeck.Ingredient;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class UrlTests
{
    [Fact]
    public async Task ListensBesideAnother()
    {
        var first = new FreeUrl()
            .Str();
        var second = new FreeUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(first),
                new Url(second),
                new Routes(new Get("/hello", () => "Hello!"))
            );
        await app.StartAsync();

        Assert.Equal(
            ["Hello!", "Hello!"],
            await Task.WhenAll(
                client.GetStringAsync($"{first}/hello"),
                client.GetStringAsync($"{second}/hello")
            )
        );
    }

    [Fact]
    public async Task ListensOnUri()
    {
        var url =
            new Uri(
                new FreeUrl()
                    .Str()
            );
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(new Get("/hello", () => "Hello!"))
            );
        await app.StartAsync();

        Assert.Equal(
            "Hello!",
            await client.GetStringAsync($"{url}hello")
        );
    }
}
