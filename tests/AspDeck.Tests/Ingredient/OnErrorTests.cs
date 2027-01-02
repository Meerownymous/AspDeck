using System.Collections.Concurrent;
using System.Net;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class OnErrorTests
{
    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task AnswersWithoutDetailsUnnamed(string environment)
    {
        using var app = new FailingApp(environment, new ConcurrentQueue<string>());
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/orders");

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
        var messages = new ConcurrentQueue<string>();
        await new HostAnswers(new FailingApp("Production", messages))
            .Answer("/orders");

        Assert.Single(messages, message => message.Contains("sold out"));
    }

    [Theory]
    [InlineData(Place.BeforeFiles)]
    [InlineData(Place.BeforeLogin)]
    [InlineData(Place.BeforeRoute)]
    public async Task CoversMiddlewareUnnamed(Place place)
    {
        using var app =
            new TestedApp(
                new AsIngredient(
                    place,
                    app => app.Use((HttpContext _, RequestDelegate _) => throw new InvalidOperationException("secret"))
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/orders");

        Assert.Equal("application/problem+json", $"{response.Content.Headers.ContentType}");
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task CoversChoiceOfRoute(string environment)
    {
        using var app =
            new TestedApp(
                () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
                new Routes(
                    new RouteGroup("/orders",
                        new Get("/", () => "Green tea"),
                        new Get("/", () => "Black tea")
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/orders");

        Assert.Equal("application/problem+json", $"{response.Content.Headers.ContentType}");
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task LeavesWrongValueAt400(string environment)
    {
        Assert.Equal(
            new Answer(HttpStatusCode.BadRequest, ""),
            await new HostAnswers(
                new TestedApp(
                    () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
                    new Routes(new Get("/orders/{number}", (int number) => number))
                )
            ).Answer("/orders/tea")
        );
    }

    [Fact]
    public async Task AnswersFromExceptionInEveryOrder()
    {
        const int PERMUTATIONS_OF_THREE = 3 * 2;
        var answers = new List<Answer>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new Url("http://localhost:5001"),
                new OnError(exception => Results.Text($"Sorry: {exception.Message}", statusCode: 503)),
                new Routes(new Get("/orders", string () => throw new InvalidOperationException("sold out")))
            )
        )
        {
            answers.Add(
                await new HostAnswers(new TestedApp(ingredients))
                    .Answer("/orders")
            );
        }

        Assert.Equal(
            Enumerable.Repeat(new Answer(HttpStatusCode.ServiceUnavailable, "Sorry: sold out"), PERMUTATIONS_OF_THREE),
            answers
        );
    }

    [Fact]
    public async Task AnswersWithoutDetailsIfOwnAnswerFails()
    {
        using var app =
            new FailingApp(
                "Production",
                new ConcurrentQueue<string>(),
                new OnError(_ => throw new TimeoutException("secret"))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/orders");

        Assert.Equal(
            """
            500 application/problem+json {"type":"https://tools.ietf.org/html/rfc9110#section-15.6.1","title":"An error occurred while processing your request.","status":500}
            """,
            $"{(int)response.StatusCode} {response.Content.Headers.ContentType} {await response.Content.ReadAsStringAsync()}"
        );
    }

    [Fact]
    public async Task LogsNoErrorIfBrowserLeaves()
    {
        using var cancellation = new CancellationTokenSource();
        var messages = new ConcurrentQueue<string>();
        await new HostAnswers(
            new AbortableApp(
                cancellation.Token,
                messages,
                new OnError(_ => Results.Text("Sorry", statusCode: 503)),
                new Routes(
                    new Get("/orders", async (CancellationToken cancel) =>
                    {
                        await cancellation.CancelAsync();
                        await Task.Delay(5_000, cancel);
                    })
                )
            )
        ).Answer("/orders");

        Assert.DoesNotContain(messages, message => message.StartsWith("Error"));
    }

    [Fact]
    public async Task AnswersOwn404()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.NotFound, ""),
            await new HostAnswers(
                new FailingApp(
                    "Production",
                    new ConcurrentQueue<string>(),
                    new OnError(_ => Results.NotFound())
                )
            ).Answer("/orders")
        );
    }

    [Fact]
    public async Task RefusesSecondBeforeStart()
    {
        using var app =
            new TestedApp(
                new OnError(_ => Results.NotFound()),
                new JoinedIngredient(new OnError())
            );

        Assert.Contains(
            "OnError, OnError",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
