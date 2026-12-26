using System.Collections.Concurrent;
using System.Net;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Tests.Logger;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class OnErrorTests
{
    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task AnswersWithoutDetailsUnnamed(string environment)
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
                new Url(url),
                new Routes(
                    new Get("/orders", string () => throw new InvalidOperationException("secret"))
                )
            );
        await app.StartAsync();
        using var response = await client.GetAsync($"{url}/orders");

        Assert.Equal(
            """
            500 application/problem+json {"type":"https://tools.ietf.org/html/rfc9110#section-15.6.1","title":"An error occurred while processing your request.","status":500}
            """,
            $"{(int)response.StatusCode} {response.Content.Headers.ContentType} {await response.Content.ReadAsStringAsync()}"
        );
    }

    [Fact]
    public async Task LogsExceptionUnnamed()
    {
        var url = new UnusedUrl()
            .Str();
        var messages = new ConcurrentQueue<string>();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new AsIngredient(
                    builder =>
                        builder.Logging.AddProvider(
                            new GivenLoggerProvider(new NotingLogger(messages))
                        ),
                    Place.Routes,
                    _ => { }
                ),
                new Routes(
                    new Get("/orders", string () => throw new InvalidOperationException("secret"))
                )
            );
        await app.StartAsync();
        using var response = await client.GetAsync($"{url}/orders");

        Assert.Single(messages, message => message.Contains("secret"));
    }

    [Theory]
    [InlineData(Place.BeforeFiles)]
    [InlineData(Place.BeforeLogin)]
    [InlineData(Place.BeforeRoute)]
    public async Task CoversMiddlewareUnnamed(Place place)
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new AsIngredient(
                    place,
                    app => app.Use((HttpContext _, RequestDelegate _) => throw new InvalidOperationException("secret"))
                )
            );
        await app.StartAsync();
        using var response = await client.GetAsync($"{url}/orders");

        Assert.Equal("application/problem+json", $"{response.Content.Headers.ContentType}");
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task CoversChoiceOfRoute(string environment)
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
                new Url(url),
                new Routes(
                    new Get("/orders", () => "Green tea"),
                    new Get("/orders", () => "Black tea")
                )
            );
        await app.StartAsync();
        using var response = await client.GetAsync($"{url}/orders");

        Assert.Equal("application/problem+json", $"{response.Content.Headers.ContentType}");
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task LeavesWrongValueAt400(string environment)
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
                new Url(url),
                new Routes(new Get("/orders/{number}", (int number) => number))
            );
        await app.StartAsync();
        using var response = await client.GetAsync($"{url}/orders/tea");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task AnswersFromExceptionInEveryOrder()
    {
        const int PERMUTATIONS_OF_FOUR = 4 * 3 * 2;
        var url = new UnusedUrl()
            .Str();
        var answers = new List<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new Url(url),
                new PlaceNotingIngredient(Place.BeforeFiles),
                new OnError(exception => Results.Text($"Sorry: {exception.Message}", statusCode: 503)),
                new Routes(
                    new Get("/orders", string () => throw new InvalidOperationException("sold out"))
                )
            )
        )
        {
            using var client = new HttpClient();
            using var app = new WebApp(ingredients);
            await app.StartAsync();
            using var response = await client.GetAsync($"{url}/orders");
            answers.Add($"{(int)response.StatusCode} {await response.Content.ReadAsStringAsync()}");
        }

        Assert.Equal(
            Enumerable.Repeat("503 Sorry: sold out", PERMUTATIONS_OF_FOUR),
            answers
        );
    }

    [Fact]
    public async Task AnswersWithoutDetailsIfOwnAnswerFails()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new WebApp(
                new Url(url),
                new OnError(_ => throw new InvalidOperationException("secret")),
                new Routes(
                    new Get("/orders", string () => throw new InvalidOperationException("sold out"))
                )
            );
        await app.StartAsync();
        using var response = await client.GetAsync($"{url}/orders");

        Assert.Equal("application/problem+json", $"{response.Content.Headers.ContentType}");
    }
}
