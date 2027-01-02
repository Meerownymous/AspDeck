using System.Net;
using AspDeck.Feature;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Eluvion;
using AspDeck.Tests.Host;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Validation;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using OneOf;
using Replycate;
using Xunit;
using IdempotencyKeyRequiringFilter = AspDeck.Tests.Route.IdempotencyKeyRequiringFilter;

namespace AspDeck.Tests.Http;

public sealed class UsualHttpAnswerTests
{
    [Theory]
    [InlineData("GET")]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("DELETE")]
    [InlineData("REPORT")]
    public async Task AnswersRefusalForEachMethod(string method) =>
        Assert.Equal(
            new Answer(HttpStatusCode.NotFound, "7"),
            await new HostAnswers(new TestedApp(new Routes(new FunctionOutcomeRoutes())))
                .Answer(new HttpRequestMessage(new HttpMethod(method), "/union/7"))
        );

    [Theory]
    [InlineData("/union/1", HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/late/1", HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/task/7", HttpStatusCode.NotFound, "7")]
    [InlineData("/value-task/7", HttpStatusCode.NotFound, "7")]
    [InlineData("/late/7", HttpStatusCode.NotFound, "7")]
    [InlineData("/done", HttpStatusCode.OK, "")]
    [InlineData("/created", HttpStatusCode.Created, "{}")]
    [InlineData("/missing", HttpStatusCode.NotFound, "7")]
    public async Task AnswersOutcome(string path, HttpStatusCode status, string body) =>
        Assert.Equal(
            new Answer(status, body),
            await new HostAnswers(new TestedApp(new Routes(new FunctionOutcomeRoutes())))
                .Answer(path)
        );

    [Theory]
    [InlineData("/text", HttpStatusCode.OK, "tea")]
    [InlineData("/record", HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/result", HttpStatusCode.Accepted, "")]
    [InlineData("/nothing", HttpStatusCode.OK, "")]
    [InlineData("/task-of-nothing", HttpStatusCode.OK, "")]
    public async Task LeavesOtherResultToFramework(string path, HttpStatusCode status, string body) =>
        Assert.Equal(
            new Answer(status, body),
            await new HostAnswers(new TestedApp(new Routes(new FunctionOutcomeRoutes())))
                .Answer(path)
        );

    [Theory]
    [InlineData("/union/{id}", "200 Order, 404 Int32")]
    [InlineData("/late/{id}", "200 Order, 404 Int32")]
    [InlineData("/done", "200 Void")]
    [InlineData("/created", "201 EventArgs")]
    [InlineData("/text", "200 String")]
    [InlineData("/record", "200 Order")]
    [InlineData("/other-union", "200 OneOf`2")]
    public async Task ListsStatus(string path, string expected)
    {
        using var app = new TestedApp(new Routes(new FunctionOutcomeRoutes()));
        await app.StartAsync();

        Assert.Equal(
            expected,
            string.Join(
                ", ",
                app.Services
                    .GetRequiredService<EndpointDataSource>()
                    .Endpoints
                    .OfType<RouteEndpoint>()
                    .First(endpoint => endpoint.RoutePattern.RawText == path)
                    .Metadata
                    .OfType<IProducesResponseTypeMetadata>()
                    .Select(answer => $"{answer.StatusCode} {answer.Type?.Name}")
                    .Order()
            )
        );
    }

    [Theory]
    [InlineData("200", """{"description":"OK","content":{"application/json":{"schema":{"$ref":"#/components/schemas/Order"}}}}""")]
    [InlineData("404", """{"description":"Not Found","content":{"application/json":{"schema":{"type":"integer","format":"int32"}}}}""")]
    public async Task DescribesOutcome(string status, string expected) =>
        Assert.Equal(
            expected,
            (
                await new DescriptionAnswers(
                    new FunctionOutcomeRoutes(),
                    "paths",
                    "/union/{id}",
                    "get",
                    "responses",
                    status
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task PrefersAnswerOfApp() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Gone, "7"),
            await new HostAnswers(
                new TestedApp(
                    new RefusalAnswers(new AnswerTo<NoSuch>(new JsonCaseAnswer(410))),
                    new Routes(new FunctionOutcomeRoutes())
                )
            ).Answer("/union/7")
        );

    [Fact]
    public async Task KeepsBadRequestOfFramework() =>
        Assert.Equal(
            new Answer(HttpStatusCode.BadRequest, ""),
            await new HostAnswers(new TestedApp(new Routes(new FunctionOutcomeRoutes())))
                .Answer("/union/seven")
        );

    [Fact]
    public async Task KeepsAnswerOfValidation() =>
        Assert.Contains(
            """{"id":["The field id must be between 1 and 9."]}""",
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new CompiledRoute(
                                new NewOrderCode(
                                    "public sealed record Search([Range(1, 9)] int Page);",
                                    """
                                    new Get("/orders/{id}", ([Range(1, 9)] int id, [AsParameters] Search search) =>
                                        new Replycate.NoSuch<int>(id))
                                    """
                                )
                            )
                        )
                    )
                ).Answer("/orders/10?page=1")
            ).Body
        );

    [Fact]
    public async Task KeepsAnswerOfFilter() =>
        Assert.Equal(
            new Answer(HttpStatusCode.BadRequest, "\"The key is missing.\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Intercepted(
                            new IdempotencyKeyRequiringFilter(),
                            new FunctionOutcomeRoutes()
                        )
                    )
                )
            ).Answer("/union/7")
        );

    [Fact]
    public async Task StopsAppWithoutAnswerToRefusal()
    {
        using var app =
            new TestedApp(
                new Routes(new Get("/orders", () => OneOf<Order, ShortageRefusal>.FromT1(new ShortageRefusal(1))))
            );

        Assert.Equal(
            "The route GET /orders cannot be built. The refusal ShortageRefusal has no answer. Name one at the route, "
            + "or for the whole app: new RefusalAnswers(new AnswerTo<ShortageRefusal>(new Conflict409())).",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task StopsAppWithSecondGoodOutcome()
    {
        using var app =
            new TestedApp(
                new Routes(new Get("/orders", () => OneOf<Order, SoldOut, NoSuch>.FromT1(new SoldOut("tea"))))
            );

        Assert.Contains(
            "The outcome SoldOut has no usual answer",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RunsFunctionOnlyForRequest()
    {
        var runs = 0;
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/health",
                        (CancellationToken _) =>
                        {
                            runs++;
                            return Task.FromResult<OneOf<Done, Unavailable>>(new Done());
                        }
                    )
                )
            );
        await app.StartAsync();
        var runsAtStart = runs;
        using var client = app.GetTestClient();
        await client.GetAsync("/health");
        await client.GetAsync("/health");

        Assert.Equal((0, 2), (runsAtStart, runs));
    }

    [Fact]
    public async Task PassesCancellationOfRequest()
    {
        var started = new TaskCompletionSource();
        var cancelled = new TaskCompletionSource();
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/health",
                        async Task<OneOf<Done, Unavailable>> (CancellationToken cancel) =>
                        {
                            cancel.Register(cancelled.SetResult);
                            started.SetResult();
                            await Task.Delay(Timeout.Infinite, cancel);
                            return new Done();
                        }
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var leaving = new CancellationTokenSource();
        var answer = client.GetAsync("/health", leaving.Token);
        await started.Task;
        await leaving.CancelAsync();

        await cancelled.Task.WaitAsync(TimeSpan.FromSeconds(10));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => answer);
    }
}
