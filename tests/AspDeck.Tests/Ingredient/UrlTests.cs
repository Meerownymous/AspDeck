using AspDeck.Ingredient;
using AspDeck.Route;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class UrlTests
{
    [Fact]
    public async Task ListensOnSeveralUrls()
    {
        var firstUrl = new UnusedUrl()
            .Str();
        var secondUrl = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(firstUrl),
                new Url(secondUrl),
                new Routes(new Get("/hello", () => "Hello!"))
            );
        await app.StartAsync();

        Assert.Equal(
            ["Hello!", "Hello!"],
            await Task.WhenAll(
                client.GetStringAsync($"{firstUrl}/hello"),
                client.GetStringAsync($"{secondUrl}/hello")
            )
        );
    }

    [Fact]
    public async Task ListensOnUri()
    {
        var url =
            new Uri(
                new UnusedUrl()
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
