using System.Net;
using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.CaseAnswer;
using AspDeck.Tests.Host;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Rules;
using AspDeck.Tests.Todos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class RespondingRouteTests
{
    [Theory]
    [InlineData("Water plants", HttpStatusCode.Created)]
    [InlineData("Buy tea", HttpStatusCode.Conflict)]
    public async Task AnswersByOutcome(string title, HttpStatusCode expected)
    {
        var todoRepo = new RamTodos(new Todo(Guid.NewGuid(), "Buy tea"));

        Assert.Equal(
            expected,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/todos")
                                .Taking(new JsonBody<NewTodo>())
                                .Responding(todoRepo.Add, new Created(), new Conflict())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/todos")
                    {
                        Content = new StringContent($$"""{"title":"{{title}}"}""", null, "application/json")
                    }
                )
            ).Status
        );
    }

    [Theory]
    [InlineData("4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001", """{"id":"4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001","title":"Drink tea"}""")]
    [InlineData("4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0002", "")]
    public async Task HandsOverPathAndBody(string id, string expected)
    {
        var todoRepo = new RamTodos(new Todo(new Guid("4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001"), "Buy tea"));

        Assert.Equal(
            expected,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Put("/todos/{id}")
                                .Taking(new RouteValue<Guid>("id"), new JsonBody<NewTodo>())
                                .Responding(todoRepo.Edit, new Ok(), new NotFound())
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Put, $"/todos/{id}")
                    {
                        Content = new StringContent("""{"title":"Drink tea"}""", null, "application/json")
                    }
                )
            ).Body
        );
    }

    [Theory]
    [InlineData("/todos/oops", """{"title":"Buy tea"}""")]
    [InlineData("/todos/4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001", "{}")]
    public async Task RunsNoMethodForRefusedRequest(string path, string body)
    {
        var runs = 0;

        Assert.Equal(
            (HttpStatusCode.BadRequest, 0),
            (
                (
                    await new HostAnswers(
                        new TestedApp(
                            new Routes(
                                new Put("/todos/{id}")
                                    .Taking(new RouteValue<Guid>("id"), new JsonBody<NewTodo>())
                                    .Responding((_, _) => runs++, new Ok())
                            )
                        )
                    ).Answer(
                        new HttpRequestMessage(HttpMethod.Put, path)
                        {
                            Content = new StringContent(body, null, "application/json")
                        }
                    )
                ).Status,
                runs
            )
        );
    }

    [Theory]
    [ClassData(typeof(CaseRoutes))]
    public async Task AnswersEachCase(int count, IRoute route) =>
        Assert.Equal(
            new[] { "230 1", "231 \"two\"", "232 true", $"233 \"{Guid.Empty}\"", "234 5.5", "235 \"6\"" }.Take(count),
            (
                await Task.WhenAll(
                    Enumerable.Range(0, count)
                        .Select(number =>
                            new HostAnswers(
                                new TestedApp(
                                    new Routes(route)
                                )
                            ).Answer($"/cases/{number}")
                        )
                )
            ).Select(answer => $"{(int)answer.Status} {answer.Body}")
        );

    [Theory]
    [ClassData(typeof(CaseRoutes))]
    public async Task ListsStatusOfEachCase(int count, IRoute route)
    {
        using var app =
            new TestedApp(
                new Routes(route)
            );
        await app.StartAsync();

        Assert.Equal(
            new[] { "400 Void", "230 Int32", "231 String", "232 Boolean", "233 Guid", "234 Double", "235 Char" }
                .Take(count + 1),
            app.Services
                .GetRequiredService<EndpointDataSource>()
                .Endpoints
                .SelectMany(endpoint => endpoint.Metadata.OfType<IProducesResponseTypeMetadata>())
                .Select(answer => $"{answer.StatusCode} {answer.Type?.Name}")
        );
    }

    [Theory]
    [ClassData(typeof(ShelfRoutes))]
    public async Task CallsEachFormOfMethod(string path, IRoute route) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"\"{path.Trim('/').Replace('/', ' ')}\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(route)
                )
            ).Answer(path)
        );

    [Theory]
    [InlineData("new Get(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(todoRepo.Search, new Ok(), new NotFound())")]
    [InlineData("new Delete(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(todoRepo.Remove, new Ok(), new NotFound())")]
    [InlineData("new Get(\"/todos\").Taking().Responding(todoRepo.All, new Ok())")]
    public void TakesMethodByNameAlone(string route) =>
        Assert.Empty(
            new CompilerErrors(new TodoCode(route))
        );

    [Theory]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, new Created())", "CS0619")]
    [InlineData("new Get(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(todoRepo.Search, new Ok())", "CS0619")]
    [InlineData("new Delete(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(todoRepo.Remove, new Ok())", "CS0619")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, new Created(), new Conflict(), new Ok())", "CS0411")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add)", "CS1501")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<Todo>()).Responding(todoRepo.Add, new Created(), new Conflict())", "CS0411")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Edit, new Ok(), new NotFound())", "CS0411")]
    [InlineData("new Put(\"/todos/{id}\").Taking(new JsonBody<NewTodo>(), new RouteValue<Guid>(\"id\")).Responding(todoRepo.Edit, new Ok(), new NotFound())", "CS0411")]
    [InlineData("new Get(\"/todos/{id}\").Taking(new RouteValue<NewTodo>(\"id\")).Responding(todo => todo, new Ok())", "CS0311")]
    [InlineData("new Post(\"/todos\").Responding(todoRepo.Add, new Created(), new Conflict())", "CS0411")]
    [InlineData("new RouteGroup(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, new Created(), new Conflict())", "CS1929")]
    [InlineData("new Get(\"/todos\").Taking().Responding(todoRepo.All, new Ok()).Responding(todoRepo.All, new Ok())", "CS1929")]
    [InlineData("new Closed(todoLogin).Taking().Responding(todoRepo.All, new Ok())", "CS1929")]
    public void RefusesMistakeAtCompileTime(string route, string error) =>
        Assert.Equal(
            [error],
            new CompilerErrors(new TodoCode(route))
        );

    [Theory]
    [InlineData("201", """{"description":"Created","content":{"application/json":{"schema":{"$ref":"#/components/schemas/Todo"}}}}""")]
    [InlineData("409", """{"description":"Conflict"}""")]
    public async Task DescribesOutcome(string status, string expected) =>
        Assert.Equal(
            expected,
            (
                await new DescriptionAnswers(
                    new Post("/todos")
                        .Taking(new JsonBody<NewTodo>())
                        .Responding(new RamTodos().Add, new Created(), new Conflict()),
                    "paths",
                    "/todos",
                    "post",
                    "responses",
                    status
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("in a Closed", HttpStatusCode.Unauthorized)]
    [InlineData("in a Limited", HttpStatusCode.TooManyRequests)]
    [InlineData("in a MiddlewareRoute", HttpStatusCode.ServiceUnavailable)]
    public async Task KeepsWhatStandsAroundIt(string place, HttpStatusCode expected)
    {
        var todos =
            new Get("/todos")
                .Taking()
                .Responding(new RamTodos().All, new Ok());
        using var app =
            new TestedApp(
                new Routes(
                    new Dictionary<string, IRoute>
                    {
                        ["in a Closed"] =
                            new Closed(
                                new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                                todos
                            ),
                        ["in a Limited"] = new Limited(1, TimeSpan.FromMinutes(1), todos),
                        ["in a MiddlewareRoute"] =
                            new MiddlewareRoute(
                                (context, _) =>
                                    Results.StatusCode(503)
                                        .ExecuteAsync(context),
                                todos
                            )
                    }[place]
                )
            );
        await app.StartAsync();

        Assert.Equal(
            expected,
            (
                await new RepeatingAnswers(2, new RunningAnswers(app))
                    .Answer("/todos")
            ).Status
        );
    }

    [Fact]
    public async Task RefusesResultOfAspNetBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/todos")
                        .Taking()
                        .Responding(() => Results.NotFound(), new Ok())
                )
            );

        Assert.Contains(
            "The route GET /todos cannot be built. Its method gives a result of ASP.NET.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesTaskWithoutValueBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Delete("/todos/{id}")
                        .Taking(new RouteValue<Guid>("id"))
                        .Responding(_ => Task.CompletedTask, new NoContent())
                )
            );

        Assert.Equal(
            "The route DELETE /todos/{id} cannot be built. "
            + "Its method gives a ValueTask or a Task without a value. Let it give a Task<…>.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
