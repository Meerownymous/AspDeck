using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Testing;

public sealed class TestedAppTests
{
    [Fact]
    public async Task AnswersBesideAppWithSameUrl()
    {
        const string URL = "http://localhost:5001";
        using var firstApp =
            new TestedApp(
                new Url(URL),
                new Routes(new Get("/drink", () => "Tea"))
            );
        using var secondApp =
            new TestedApp(
                new Url(URL),
                new Routes(new Get("/drink", () => "Coffee"))
            );
        await Task.WhenAll(firstApp.StartAsync(), secondApp.StartAsync());
        using var firstClient = firstApp.GetTestClient();
        using var secondClient = secondApp.GetTestClient();

        Assert.Equal(
            ["Tea", "Coffee"],
            await Task.WhenAll(
                firstClient.GetStringAsync("/drink"),
                secondClient.GetStringAsync("/drink")
            )
        );
    }

    [Fact]
    public async Task ReplacesServerOfApp()
    {
        using var app =
            new TestedApp(
                new AsIngredient(builder => builder.WebHost.UseKestrel()),
                new Routes(new Get("/hello", () => "Hello!"))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();

        Assert.Equal(
            "Hello!",
            await client.GetStringAsync("/hello")
        );
    }

    [Fact]
    public void RunsOnGivenBuilder()
    {
        var builder = WebApplication.CreateBuilder([]);
        builder.Services.AddSingleton(new Uri("http://shop.example"));
        using var app = new TestedApp(builder);

        Assert.Equal("shop.example", app.Services.GetRequiredService<Uri>().Host);
    }
}
