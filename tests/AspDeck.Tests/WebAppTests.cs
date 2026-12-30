using System.Collections.Concurrent;
using System.Text.Json;
using System.Net;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Ingredient;
using AspDeck.Tests.Logger;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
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
            new TestedApp(
                new AsIngredient(Place.Routes, _ => actedPlaces.Add(Place.Routes)),
                new AsIngredient(Place.BeforeRoute, _ => actedPlaces.Add(Place.BeforeRoute)),
                new AsIngredient(Place.Login, _ => actedPlaces.Add(Place.Login)),
                new AsIngredient(Place.RequestLimit, _ => actedPlaces.Add(Place.RequestLimit)),
                new AsIngredient(Place.BeforeLogin, _ => actedPlaces.Add(Place.BeforeLogin)),
                new AsIngredient(Place.Files, _ => actedPlaces.Add(Place.Files)),
                new AsIngredient(Place.BeforeFiles, _ => actedPlaces.Add(Place.BeforeFiles)),
                new AsIngredient(Place.Https, _ => actedPlaces.Add(Place.Https)),
                new AsIngredient(Place.ReverseProxy, _ => actedPlaces.Add(Place.ReverseProxy)),
                new AsIngredient(Place.Compression, _ => actedPlaces.Add(Place.Compression)),
                new AsIngredient(Place.OnError, _ => actedPlaces.Add(Place.OnError)),
                new AsIngredient(Place.Address, _ => actedPlaces.Add(Place.Address))
            );
        await app.StartAsync();

        Assert.Equal(
            [
                Place.Address, Place.OnError, Place.Compression, Place.ReverseProxy,
                Place.Https, Place.BeforeFiles, Place.Files, Place.BeforeLogin, Place.RequestLimit, Place.Login,
                Place.BeforeRoute, Place.Routes
            ],
            actedPlaces
        );
    }

    [Fact]
    public async Task AnswersAlikeInEveryOrder()
    {
        const int PERMUTATIONS_OF_FIVE = 5 * 4 * 3 * 2;
        var answers = new List<Answer>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new PlaceNotingIngredient(Place.BeforeFiles),
                new PlaceNotingIngredient(Place.BeforeLogin),
                new PlaceNotingIngredient(Place.BeforeRoute),
                new Routes(
                    new Closed(
                        new BasicAuthLogin(
                            new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                        ),
                        new Get("/places", (HttpResponse response) => $"{response.Headers["Places"]}")
                    )
                ),
                new Json(_ => { })
            )
        )
        {
            answers.Add(
                await new CredentialsSendingAnswers("ada", "green tea", new TestedApp(ingredients))
                    .Answer(new HttpRequestMessage(HttpMethod.Get, "/places"))
            );
        }

        Assert.Equal(
            Enumerable.Repeat(new Answer(HttpStatusCode.OK, "BeforeFiles,BeforeLogin,BeforeRoute"), PERMUTATIONS_OF_FIVE),
            answers
        );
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

    [Fact]
    public async Task LogsWhyItDoesNotStart()
    {
        var messages = new ConcurrentQueue<string>();
        using var app =
            new WebApp(
                new Routes(new Get("/orders/{id}/{id}", (string id) => id)),
                new Log(
                    new ProviderTarget(() => new BufferingLoggerProvider(messages))
                )
            );
        await Record.ExceptionAsync(() => app.StartAsync());

        Assert.StartsWith(
            "Critical: The app does not start. Microsoft.AspNetCore.Routing.Patterns.RoutePatternException",
            Assert.Single(messages)
        );
    }

    [Fact]
    public async Task RefusesLogWithoutTarget()
    {
        using var app =
            new TestedApp(
                new AsIngredient(builder => builder.Logging.ClearProviders())
            );

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync());
    }

    [Fact]
    public async Task KeepsAuthorizationOfAspNet()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new HostAnswers(
                new TestedApp(
                    new AsIngredient(
                        builder =>
                        {
                            builder.Services
                                .AddAuthentication("Bearer")
                                .AddBearerToken("Bearer");
                            builder.Services.AddAuthorization();
                        },
                        Place.Routes,
                        app =>
                            app.MapGet("/orders", () => "Green tea")
                                .RequireAuthorization()
                    )
                )
            ).Answer("/orders")
        );
    }

    [Fact]
    public void BringsNoEluvionAlong()
    {
        using var libraries =
            JsonDocument.Parse(
                File.ReadAllText(
                    Path.Combine(AppContext.BaseDirectory, "AspDeck.Tests.deps.json")
                )
            );

        Assert.Equal(
            ["OneOf"],
            libraries.RootElement
                .GetProperty("targets")
                .GetProperty(".NETCoreApp,Version=v10.0")
                .GetProperty("AspDeck/1.0.0")
                .GetProperty("dependencies")
                .EnumerateObject()
                .Select(library => library.Name)
                .Except(["Snippers.Harsh"])
        );
    }
}
