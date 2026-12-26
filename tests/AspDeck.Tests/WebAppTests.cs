using System.Collections.Concurrent;
using System.Net;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Tests.Ingredient;
using AspDeck.Tests.Logger;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing.Patterns;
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
            new WebApp(
                new AsIngredient(Place.Routes, _ => actedPlaces.Add(Place.Routes)),
                new AsIngredient(Place.BeforeRoute, _ => actedPlaces.Add(Place.BeforeRoute)),
                new AsIngredient(Place.BeforeLogin, _ => actedPlaces.Add(Place.BeforeLogin)),
                new AsIngredient(Place.BeforeFiles, _ => actedPlaces.Add(Place.BeforeFiles)),
                new AsIngredient(Place.OnError, _ => actedPlaces.Add(Place.OnError)),
                new AsIngredient(Place.Address, _ => actedPlaces.Add(Place.Address)),
                new Url(new UnusedUrl().Str)
            );
        await app.StartAsync();

        Assert.Equal(
            [
                Place.Address, Place.OnError, Place.BeforeFiles, Place.BeforeLogin, Place.BeforeRoute, Place.Routes
            ],
            actedPlaces
        );
    }

    [Fact]
    public async Task AnswersAlikeInEveryOrder()
    {
        const int PERMUTATIONS_OF_FIVE = 5 * 4 * 3 * 2;
        var url = new UnusedUrl()
            .Str();
        var answers = new List<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new Url(url),
                new PlaceNotingIngredient(Place.BeforeFiles),
                new PlaceNotingIngredient(Place.BeforeLogin),
                new PlaceNotingIngredient(Place.BeforeRoute),
                new Routes(new Get("/places", (HttpResponse response) => $"{response.Headers["Places"]}"))
            )
        )
        {
            using var client = new HttpClient();
            using var app = new WebApp(ingredients);
            await app.StartAsync();
            answers.Add(
                await client.GetStringAsync($"{url}/places")
            );
        }

        Assert.Equal(
            Enumerable.Repeat("BeforeFiles,BeforeLogin,BeforeRoute", PERMUTATIONS_OF_FIVE),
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

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    public async Task LogsFailureAheadOfBuiltApp(int logPosition)
    {
        var messages = new ConcurrentQueue<string>();
        var ingredients =
            new List<IIngredient>
            {
                // The failing ingredient is part of another one.
                new JoinedIngredient(
                    new AsIngredient(_ => throw new TimeoutException("no secret"))
                )
            };
        ingredients.Insert(
            logPosition,
            new Log(
                new ProviderTarget(() => new BufferingLoggerProvider(messages))
            )
        );
        using var app = new WebApp([.. ingredients]);
        await Record.ExceptionAsync(() => app.StartAsync());

        Assert.Single(messages, message => message.Contains("no secret"));
    }

    [Fact]
    public async Task RefusesLogWithoutTarget()
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new AsIngredient(builder => builder.Logging.ClearProviders())
            );

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync());
    }

    [Fact]
    public async Task WarnsOfLogLevelOfNone()
    {
        var standardError = Console.Error;
        using var printed = new StringWriter();
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new AsIngredient(builder => builder.Configuration["Logging:LogLevel:Default"] = "None"),
                new Log(new ConsoleTarget())
            );
        Console.SetError(printed);
        await app.StartAsync();
        Console.SetError(standardError);

        Assert.Contains("The log is turned off for AspDeck.WebApp", printed.ToString());
    }

    [Fact]
    public async Task PrintsWhyItDoesNotStartAtLogLevelOfNone()
    {
        var standardError = Console.Error;
        using var printed = new StringWriter();
        using var app =
            new WebApp(
                new Routes(new Get("/silent/{id}/{id}", (string id) => id)),
                new AsIngredient(builder => builder.Configuration["Logging:LogLevel:Default"] = "None"),
                // On Windows ASP.NET has an event log that None leaves on.
                new Log(new ConsoleTarget())
            );
        Console.SetError(printed);
        await Record.ExceptionAsync(() => app.StartAsync());
        Console.SetError(standardError);

        Assert.Contains("RoutePatternException", printed.ToString());
    }

    [Fact]
    public async Task PrintsWhyItDoesNotStartIfLogFails()
    {
        var standardError = Console.Error;
        using var printed = new StringWriter();
        using var app =
            new WebApp(
                new Routes(new Get("/printed/{id}/{id}", (string id) => id)),
                new Log(
                    new ProviderTarget(() => new DisposeRefusingLoggerProvider())
                )
            );
        Console.SetError(printed);
        await Record.ExceptionAsync(() => app.StartAsync());
        Console.SetError(standardError);

        Assert.Matches("(?s)RoutePatternException.*TimeoutException", printed.ToString());
    }

    [Fact]
    public async Task PrintsWhyItDoesNotStartIfTargetIsNeverMade()
    {
        var standardError = Console.Error;
        using var printed = new StringWriter();
        using var app =
            new WebApp(
                new Log(
                    new ProviderTarget(() => throw new TimeoutException("no log server"))
                )
            );
        Console.SetError(printed);
        await Record.ExceptionAsync(() => app.StartAsync());
        Console.SetError(standardError);

        Assert.Contains("no log server", printed.ToString());
    }

    [Fact]
    public async Task ThrowsWhyItDoesNotStartIfLogFails()
    {
        using var app =
            new WebApp(
                new Routes(new Get("/orders/{id}/{id}", (string id) => id)),
                new Log(
                    new ProviderTarget(() => new DisposeRefusingLoggerProvider())
                )
            );

        await Assert.ThrowsAsync<RoutePatternException>(() => app.StartAsync());
    }

    [Fact]
    public async Task KeepsAuthorizationOfAspNet()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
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
            );
        await app.StartAsync();
        using var response = await client.GetAsync($"{url}/orders");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
