using AspDeck.Ingredient;
using AspDeck.Route;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests;

public sealed class WebAppTests
{
    [Fact]
    public async Task AnswersIfUrlComesFirst()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new Routes(new Get("/hello", () => "Hello!"))
            );
        await app.StartAsync();

        Assert.Equal(
            "Hello!",
            await client.GetStringAsync($"{url}/hello")
        );
    }

    [Fact]
    public async Task AnswersIfRoutesComeFirst()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Routes(new Get("/hello", () => "Hello!")),
                new Url(url)
            );
        await app.StartAsync();

        Assert.Equal(
            "Hello!",
            await client.GetStringAsync($"{url}/hello")
        );
    }

    [Fact]
    public async Task ActsInOrderOfPlaces()
    {
        var actedPlaces = new List<Place>();
        using var app =
            new WebApp(
                new AsIngredient(Place.Routes, _ => actedPlaces.Add(Place.Routes)),
                new AsIngredient(Place.Address, _ => actedPlaces.Add(Place.Address)),
                new Url(new UnusedUrl().Str)
            );
        await app.StartAsync();

        Assert.Equal([Place.Address, Place.Routes], actedPlaces);
    }

    [Fact]
    public void OffersServicesOfIngredient()
    {
        using var app =
            new WebApp(
                new AsIngredient(
                    builder => builder.Services.AddSingleton(new Uri("http://shop.example")),
                    Place.Routes,
                    _ => { }
                )
            );

        Assert.Equal("shop.example", app.Services.GetRequiredService<Uri>().Host);
    }

    [Fact]
    public void RunsOnGivenBuilder()
    {
        var builder = WebApplication.CreateBuilder([]);
        builder.Services.AddSingleton(new Uri("http://shop.example"));
        using var app = new WebApp(builder);

        Assert.Equal("shop.example", app.Services.GetRequiredService<Uri>().Host);
    }

    [Fact]
    public void StaysUnbuiltWithoutUse()
    {
        var built = false;
        new WebApp(() =>
        {
            built = true;
            return WebApplication.CreateBuilder([]);
        }).Dispose();

        Assert.False(built);
    }
}
