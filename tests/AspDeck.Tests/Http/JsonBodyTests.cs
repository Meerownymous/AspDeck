using System.Net;
using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.OpenApi;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Todos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class JsonBodyTests
{
    [Theory]
    [InlineData("""{"title":"Buy tea"}""", "application/json")]
    [InlineData("""{"TITLE":"Buy tea"}""", "application/json")]
    [InlineData("{}", "application/json")]
    [InlineData("""{"title":null}""", "application/json")]
    [InlineData("""{"title":7}""", "application/json")]
    [InlineData("null", "application/json")]
    [InlineData("", "application/json")]
    [InlineData("{", "application/json")]
    [InlineData("""{"title":"Buy tea"}""", "text/plain")]
    [InlineData("title=Buy+tea", "application/x-www-form-urlencoded")]
    public async Task AnswersAsFunctionWithRecord(string body, string format)
    {
        var routes =
            new Routes(
                new Post("/function", (NewTodo todo) => Results.Json(todo)),
                new Post("/method")
                    .Taking(new JsonBody<NewTodo>())
                    .Responding(todo => todo, new Ok())
            );

        var expected =
            await new HostAnswers(
                new TestedApp(routes)
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/function")
                {
                    Content = new StringContent(body, null, format)
                }
            );

        Assert.Equal(
            expected,
            await new HostAnswers(
                new TestedApp(routes)
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/method")
                {
                    Content = new StringContent(body, null, format)
                }
            )
        );
    }

    [Theory]
    [InlineData("", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("null", "application/json", HttpStatusCode.BadRequest)]
    [InlineData("tea", "text/plain", HttpStatusCode.UnsupportedMediaType)]
    public async Task RefusesWhatIsNoRecord(string body, string format, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/todos")
                                .Taking(new JsonBody<NewTodo>())
                                .Responding(todo => todo, new Ok())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/todos")
                    {
                        Content = new StringContent(body, null, format)
                    }
                )
            ).Status
        );

    [Fact]
    public async Task NamesMissingValue() =>
        Assert.Contains(
            """
            "errors":{"title":["The value is missing."]}
            """,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/todos")
                                .Taking(new JsonBody<NewTodo>())
                                .Responding(todo => todo, new Ok())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/todos")
                    {
                        Content = new StringContent("{}", null, "application/json")
                    }
                )
            ).Body
        );

    [Fact]
    public async Task ThrowsAtBadBodyIfAppWantsIt() =>
        Assert.Equal(
            new Answer(
                HttpStatusCode.InternalServerError,
                "Failed to read parameter \"NewTodo body\" from the request body as JSON."
            ),
            await new HostAnswers(
                new TestedApp(
                    new AsIngredient(app =>
                        app.Services.Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = true)
                    ),
                    new OnError(exception => Results.Text(exception.Message, statusCode: 500)),
                    new Routes(
                        new Post("/todos")
                            .Taking(new JsonBody<NewTodo>())
                            .Responding(todo => todo, new Ok())
                    )
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/todos")
                {
                    Content = new StringContent("{}", null, "application/json")
                }
            )
        );

    [Fact]
    public async Task RefusesSecondBodyBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/todos")
                        .Taking(new JsonBody<NewTodo>(), new JsonBody<Todo>())
                        .Responding((_, todo) => todo, new Ok())
                )
            );

        Assert.Equal(
            "The route POST /todos cannot be built. It takes the body twice. Take one record with all its values.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("body first")]
    [InlineData("path first")]
    public async Task ListsOneRefusalBesideValueOfPath(string order)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Dictionary<string, IRoute>
                    {
                        ["body first"] =
                            new Put("/todos/{id}")
                                .Taking(new JsonBody<NewTodo>(), new RouteValue<int>("id"))
                                .Responding((_, id) => id, new NoContent()),
                        ["path first"] =
                            new Put("/todos/{id}")
                                .Taking(new RouteValue<int>("id"), new JsonBody<NewTodo>())
                                .Responding((id, _) => id, new NoContent())
                    }[order]
                )
            );
        await app.StartAsync();

        Assert.Equal(
            ["400 HttpValidationProblemDetails", "204 Void"],
            app.Services
                .GetRequiredService<EndpointDataSource>()
                .Endpoints
                .SelectMany(endpoint => endpoint.Metadata.OfType<IProducesResponseTypeMetadata>())
                .Select(answer => $"{answer.StatusCode} {answer.Type?.Name}")
        );
    }

    [Fact]
    public async Task DescribesBody() =>
        Assert.Equal(
            """{"content":{"application/json":{"schema":{"$ref":"#/components/schemas/NewTodo"}}},"required":true}""",
            (
                await new DescriptionAnswers(
                    new Post("/todos")
                        .Taking(new JsonBody<NewTodo>())
                        .Responding(todo => todo, new Created()),
                    "paths",
                    "/todos",
                    "post",
                    "requestBody"
                ).Answer("/openapi.json")
            ).Body
        );
}
