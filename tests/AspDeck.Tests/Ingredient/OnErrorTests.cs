using System.Collections.Concurrent;
using System.Net;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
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
        using var app = new FailingApp(environment, url, new ConcurrentQueue<string>());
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
        using var app = new FailingApp("Production", url, messages);
        await app.StartAsync();
        using var response = await client.GetAsync($"{url}/orders");

        Assert.Single(messages, message => message.Contains("sold out"));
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
        const int PERMUTATIONS_OF_THREE = 3 * 2;
        var url = new UnusedUrl()
            .Str();
        var answers = new List<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new Url(url),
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
            Enumerable.Repeat("503 Sorry: sold out", PERMUTATIONS_OF_THREE),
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
            new FailingApp(
                "Production",
                url,
                new ConcurrentQueue<string>(),
                new OnError(_ => throw new TimeoutException("secret"))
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
    public async Task AnswersOwn404()
    {
        var url = new UnusedUrl()
            .Str();
        using var client = new HttpClient();
        using var app =
            new FailingApp(
                "Production",
                url,
                new ConcurrentQueue<string>(),
                new OnError(_ => Results.NotFound())
            );
        await app.StartAsync();
        using var response = await client.GetAsync($"{url}/orders");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task RefusesSecondBeforeStart()
    {
        using var app =
            new WebApp(
                new Url(new UnusedUrl().Str),
                new OnError(_ => Results.NotFound()),
                new JoinedIngredient(new OnError())
            );

        Assert.Contains(
            "OnError, OnError",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
