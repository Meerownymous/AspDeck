using System.Collections.Concurrent;
using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Http;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Rules;
using AspDeck.Tests.Todos;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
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
                                .Responding(todoRepo.Add, new Created201(), new Conflict409())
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
                                .Responding(todoRepo.Edit, new Ok200(), new NotFound404())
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
                                    .Responding((_, _) => runs++, new Ok200())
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
    [ClassData(typeof(FunctionFirstCaseRoutes))]
    public async Task AnswersFirstCaseByFunction(int count, IRoute route) =>
        Assert.Equal(
            new[] { "201 1", "231 \"two\"", "232 true", $"233 \"{Guid.Empty}\"", "234 5.5", "235 \"6\"" }.Take(count),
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
    [ClassData(typeof(FunctionFirstCaseRoutes))]
    public async Task ListsStatusOfFunctionAndAnswers(int count, IRoute route)
    {
        using var app =
            new TestedApp(
                new Routes(route)
            );
        await app.StartAsync();

        Assert.Equal(
            new[] { "400 Void", "201 Int32", "231 String", "232 Boolean", "233 Guid", "234 Double", "235 Char" }
                .Take(count + 1),
            app.Services
                .GetRequiredService<EndpointDataSource>()
                .Endpoints
                .SelectMany(endpoint => endpoint.Metadata.OfType<IProducesResponseTypeMetadata>())
                .Select(answer => $"{answer.StatusCode} {answer.Type?.Name}")
        );
    }

    [Theory]
    [ClassData(typeof(FunctionFirstShelfRoutes))]
    public async Task AnswersEachFormOfMethodByFunction(string path, IRoute route) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"\"{path.Trim('/').Replace('/', ' ')}\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(route)
                )
            ).Answer(path)
        );

    [Fact]
    public async Task SendsAddressOfTodo()
    {
        var todoRepo = new RamTodos();
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/todos")
                        .Taking(new JsonBody<NewTodo>())
                        .Responding(
                            todoRepo.Add,
                            todo => TypedResults.Created($"/todos/{todo.Id}", todo),
                            new Conflict409()
                        )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/todos",
                new StringContent("""{"title":"Buy tea"}""", null, "application/json")
            );

        Assert.Equal(
            todoRepo.All()
                .Select(todo => $"/todos/{todo.Id}"),
            [$"{response.Headers.Location}"]
        );
    }

    [Theory]
    [InlineData("201", """{"description":"Created","content":{"application/json":{"schema":{"$ref":"#/components/schemas/Todo"}}}}""")]
    [InlineData("409", """{"description":"Conflict"}""")]
    public async Task DescribesFunctionAndAnswers(string status, string expected) =>
        Assert.Equal(
            expected,
            (
                await new DescriptionAnswers(
                    new Post("/todos")
                        .Taking(new JsonBody<NewTodo>())
                        .Responding(
                            new RamTodos().Add,
                            todo => TypedResults.Created($"/todos/{todo.Id}", todo),
                            new Conflict409()
                        ),
                    "paths",
                    "/todos",
                    "post",
                    "responses",
                    status
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("new Get(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(todoRepo.Search, new Ok200(), new NotFound404())")]
    [InlineData("new Delete(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(todoRepo.Remove, new Ok200(), new NotFound404())")]
    [InlineData("new Get(\"/todos\").Taking().Responding(todoRepo.All, new Ok200())")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, todo => TypedResults.Created($\"/todos/{todo.Id}\", todo), new Conflict409())")]
    [InlineData("new Get(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(todoRepo.Search, TypedResults.Ok, new NotFound404())")]
    [InlineData("new Delete(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(todoRepo.Remove, todo => TypedResults.Ok(todo.Id), new NotFound404())")]
    [InlineData("new Put(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\"), new JsonBody<NewTodo>()).Responding(todoRepo.Edit, todo => TypedResults.Ok(todo.Id), new NotFound404())")]
    public void TakesMethodByNameAlone(string route) =>
        Assert.Empty(
            new CompilerErrors(new TodoCode(route))
        );

    [Theory]
    [ClassData(typeof(OutcomeMethodForms))]
    public void TakesFunctionAheadOfAnswers(string values, string method) =>
        Assert.Empty(
            new CompilerErrors(
                new SeveralOutcomesCode(values, method, "todo => TypedResults.Ok(todo.Title)")
            )
        );

    [Theory]
    [ClassData(typeof(OutcomeMethodForms))]
    public void TakesAnswerForEachOutcome(string values, string method) =>
        Assert.Empty(
            new CompilerErrors(
                new SeveralOutcomesCode(values, method, "new Ok200()")
            )
        );

    [Theory]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "CS1501")]
    public void RefusesSixthValue(string values, string error) =>
        Assert.Equal(
            [error],
            new CompilerErrors(
                new TodoCode(
                    $"new Get(\"/todos/{{id}}\").Taking({values}).Responding((a, b, c, d, e, f) => a, new Ok200())"
                )
            )
        );

    [Theory]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, new Created201())", "CS0619")]
    [InlineData("new Get(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(todoRepo.Search, new Ok200())", "CS0619")]
    [InlineData("new Delete(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(todoRepo.Remove, new Ok200())", "CS0619")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, new Created201(), new Conflict409(), new Ok200())", "CS0411")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add)", "CS1501")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<Todo>()).Responding(todoRepo.Add, new Created201(), new Conflict409())", "CS0411")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Edit, new Ok200(), new NotFound404())", "CS0411")]
    [InlineData("new Put(\"/todos/{id}\").Taking(new JsonBody<NewTodo>(), new RouteValue<Guid>(\"id\")).Responding(todoRepo.Edit, new Ok200(), new NotFound404())", "CS0411")]
    [InlineData("new Get(\"/todos/{id}\").Taking(new RouteValue<NewTodo>(\"id\")).Responding(todo => todo, new Ok200())", "CS0311")]
    [InlineData("new Post(\"/todos\").Responding(todoRepo.Add, new Created201(), new Conflict409())", "CS0411")]
    [InlineData("new RouteGroup(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, new Created201(), new Conflict409())", "CS1929")]
    [InlineData("new Get(\"/todos\").Taking().Responding(todoRepo.All, new Ok200()).Responding(todoRepo.All, new Ok200())", "CS1929")]
    [InlineData("new Closed(todoLogin).Taking().Responding(todoRepo.All, new Ok200())", "CS1929")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, todo => TypedResults.Created($\"/todos/{todo.Id}\", todo))", "CS0619")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, todo => TypedResults.Created($\"/todos/{todo.Id}\", todo), new Conflict409(), new Ok200())", "CS1061")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, new Created201(), todo => TypedResults.Created($\"/todos/{todo.Id}\", todo))", "CS1660")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, todo => TypedResults.Created($\"/todos/{todo.Id}\", todo), _ => TypedResults.Conflict())", "CS1061")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, duplicate => TypedResults.Ok(duplicate.Reason), new Conflict409())", "CS1061")]
    [InlineData("new Post(\"/todos\").Taking(new JsonBody<NewTodo>()).Responding(todoRepo.Add, todo => todo, new Conflict409())", "CS0029", "CS1662")]
    [InlineData("new Get(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(todoRepo.Search, todo => TypedResults.Ok(todo.Id))", "CS0619")]
    [InlineData("new Get(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\")).Responding(todoRepo.Search, todo => TypedResults.Ok(todo.Id), new NotFound404(), new Ok200())", "CS1061")]
    [InlineData("new Put(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\"), new JsonBody<NewTodo>()).Responding(todoRepo.Edit, todo => TypedResults.Ok(todo.Id))", "CS0619")]
    [InlineData("new Put(\"/todos/{id}\").Taking(new RouteValue<Guid>(\"id\"), new JsonBody<NewTodo>()).Responding(todoRepo.Edit, todo => TypedResults.Ok(todo.Id), new NotFound404(), new Ok200())", "CS1061")]
    public void RefusesMistakeAtCompileTime(string route, params string[] errors) =>
        Assert.Equal(
            errors,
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
                        .Responding(new RamTodos().Add, new Created201(), new Conflict409()),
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
    [InlineData("in an Intercepted", HttpStatusCode.ServiceUnavailable)]
    public async Task KeepsWhatStandsAroundIt(string place, HttpStatusCode expected)
    {
        var todos =
            new Get("/todos")
                .Taking()
                .Responding(new RamTodos().All, new Ok200());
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
                        ["in an Intercepted"] =
                            new Intercepted(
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
                        .Responding(() => Results.NotFound(), new Ok200())
                )
            );

        Assert.Contains(
            "The route GET /todos cannot be built. Its method gives a result of ASP.NET.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [ClassData(typeof(ValueTaskRoutes))]
    public async Task RefusesValueTaskBeforeStart(IRoute route)
    {
        using var app =
            new TestedApp(
                new Routes(route)
            );

        Assert.EndsWith(
            " cannot be built. Its outcome is still to be awaited, such as a ValueTask. Let its method give a Task.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [ClassData(typeof(NamedMethodRoutes))]
    public async Task SendsValueOfNamedMethod(string path, IRoute route) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"\"{path.Trim('/').Replace('/', ' ')}\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(route)
                )
            ).Answer(path)
        );

    [Theory]
    [ClassData(typeof(OutcomelessShelfRoutes))]
    public async Task AnswersOnceMethodIsDone(string path, Func<ConcurrentQueue<string>, IRoute> notesAsRoute)
    {
        var notes = new ConcurrentQueue<string>();

        Assert.Equal(
            $"204 {path.Trim('/').Replace('/', ' ')}",
            $"{
                (int)(
                    await new HostAnswers(
                        new TestedApp(
                            new Routes(
                                notesAsRoute(notes)
                            )
                        )
                    ).Answer(
                        new HttpRequestMessage(HttpMethod.Delete, path)
                    )
                ).Status
            } {string.Join(", ", notes)}"
        );
    }

    [Fact]
    public async Task SendsNoAnswerIfMethodFailsLater() =>
        Assert.Equal(
            HttpStatusCode.InternalServerError,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Delete("/todos")
                                .Taking()
                                .Responding(
                                    async () =>
                                    {
                                        await Task.Yield();
                                        throw new InvalidOperationException("The disk is full.");
                                    },
                                    new NoContent204()
                                )
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Delete, "/todos")
                )
            ).Status
        );

    [Fact]
    public async Task RunsNoOutcomelessMethodForRefusedRequest()
    {
        var notes = new ConcurrentQueue<int>();

        Assert.Equal(
            (HttpStatusCode.BadRequest, 0),
            (
                (
                    await new HostAnswers(
                        new TestedApp(
                            new Routes(
                                new Delete("/shelf/{number}")
                                    .Taking(new RouteValue<int>("number"))
                                    .Responding(notes.Enqueue, new NoContent204())
                            )
                        )
                    ).Answer(
                        new HttpRequestMessage(HttpMethod.Delete, "/shelf/oops")
                    )
                ).Status,
                notes.Count
            )
        );
    }

    [Fact]
    public async Task DescribesAnswerWithoutBody() =>
        Assert.Equal(
            """{"204":{"description":"No Content"}}""",
            (
                await new DescriptionAnswers(
                    new Delete("/todos")
                        .Taking()
                        .Responding(new ConcurrentQueue<Todo>().Clear, new NoContent204()),
                    "paths",
                    "/todos",
                    "delete",
                    "responses"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("", "void Work()")]
    [InlineData("", "Task Work()")]
    [InlineData("", "Task Work(CancellationToken cancel)")]
    [InlineData("new RouteValue<Guid>(\"id\")", "void Work(Guid a)")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task Work(Guid a)")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task Work(Guid a, CancellationToken cancel)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "void Work(Guid a, Guid b)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, CancellationToken cancel)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "void Work(Guid a, Guid b, Guid c)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, CancellationToken cancel)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "void Work(Guid a, Guid b, Guid c, Guid d)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, Guid d)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, Guid d, CancellationToken cancel)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "void Work(Guid a, Guid b, Guid c, Guid d, Guid e)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, Guid d, Guid e)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, Guid d, Guid e, CancellationToken cancel)")]
    public void TakesMethodThatReturnsNothing(string values, string method) =>
        Assert.Empty(
            new CompilerErrors(
                new MethodRouteCode(values, method, "new NoContent204()")
            )
        );

    [Theory]
    [InlineData("", "void Work()", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("", "Task Work()", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("", "Task Work(CancellationToken cancel)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("", "OneOf<int, bool> Work()", "new NoContent204()", "CS0619")]
    [InlineData("", "Task<OneOf<int, bool>> Work()", "new NoContent204()", "CS0619")]
    [InlineData("", "Task<OneOf<int, bool>> Work(CancellationToken cancel)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "void Work(Guid a)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task Work(Guid a)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task Work(Guid a, CancellationToken cancel)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\")", "OneOf<int, bool> Work(Guid a)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<OneOf<int, bool>> Work(Guid a)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<OneOf<int, bool>> Work(Guid a, CancellationToken cancel)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "void Work(Guid a, Guid b)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, CancellationToken cancel)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<int, bool> Work(Guid a, Guid b)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<int, bool>> Work(Guid a, Guid b)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<int, bool>> Work(Guid a, Guid b, CancellationToken cancel)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "void Work(Guid a, Guid b, Guid c)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, CancellationToken cancel)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<int, bool> Work(Guid a, Guid b, Guid c)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<int, bool>> Work(Guid a, Guid b, Guid c)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<int, bool>> Work(Guid a, Guid b, Guid c, CancellationToken cancel)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "void Work(Guid a, Guid b, Guid c, Guid d)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, Guid d)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, Guid d, CancellationToken cancel)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<int, bool> Work(Guid a, Guid b, Guid c, Guid d)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<int, bool>> Work(Guid a, Guid b, Guid c, Guid d)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<int, bool>> Work(Guid a, Guid b, Guid c, Guid d, CancellationToken cancel)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "void Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, Guid d, Guid e, CancellationToken cancel)", "new NoContent204(), new NotFound404()", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<int, bool> Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<int, bool>> Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<int, bool>> Work(Guid a, Guid b, Guid c, Guid d, Guid e, CancellationToken cancel)", "new NoContent204()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "ValueTask Work(Guid a, CancellationToken cancel)", "new NoContent204()", "CS1929")]
    public void RefusesNamedMethodAtCompileTime(string values, string method, string answers, string error) =>
        Assert.Equal(
            [error],
            new CompilerErrors(
                new MethodRouteCode(values, method, answers)
            )
        );

    [Theory]
    [ClassData(typeof(FunctionShelfRoutes))]
    public async Task AnswersOnlyOutcomeByFunction(string path, IRoute route) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"\"{path.Trim('/').Replace('/', ' ')}\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(route)
                )
            ).Answer(path)
        );

    [Fact]
    public async Task SendsAddressOfOnlyOutcome()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/todos")
                        .Taking(new JsonBody<NewTodo>())
                        .Responding(
                            wish => new Todo(Guid.Empty, wish.Title),
                            todo => TypedResults.Created($"/todos/{todo.Id}", todo)
                        )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/todos",
                new StringContent("""{"title":"Buy tea"}""", null, "application/json")
            );

        Assert.Equal(
            (HttpStatusCode.Created, $"/todos/{Guid.Empty}"),
            (response.StatusCode, $"{response.Headers.Location}")
        );
    }

    [Fact]
    public async Task DescribesFunctionForOnlyOutcome() =>
        Assert.Equal(
            """{"description":"Created","content":{"application/json":{"schema":{"$ref":"#/components/schemas/Todo"}}}}""",
            (
                await new DescriptionAnswers(
                    new Post("/todos")
                        .Taking(new JsonBody<NewTodo>())
                        .Responding(
                            wish => new Todo(Guid.NewGuid(), wish.Title),
                            todo => TypedResults.Created($"/todos/{todo.Id}", todo)
                        ),
                    "paths",
                    "/todos",
                    "post",
                    "responses",
                    "201"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task RefusesFunctionWithoutOutcomeBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Delete("/todos")
                        .Taking()
                        .Responding(() => Task.CompletedTask, _ => TypedResults.NoContent())
                )
            );

        Assert.Contains(
            "The route DELETE /todos cannot be built. Its outcome is itself a Task.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("", "Version Work()")]
    [InlineData("", "Task<Version> Work()")]
    [InlineData("", "Task<Version> Work(CancellationToken cancel)")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Version Work(Guid a)")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<Version> Work(Guid a)")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<Version> Work(Guid a, CancellationToken cancel)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Version Work(Guid a, Guid b)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<Version> Work(Guid a, Guid b)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<Version> Work(Guid a, Guid b, CancellationToken cancel)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Version Work(Guid a, Guid b, Guid c)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<Version> Work(Guid a, Guid b, Guid c)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<Version> Work(Guid a, Guid b, Guid c, CancellationToken cancel)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Version Work(Guid a, Guid b, Guid c, Guid d)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<Version> Work(Guid a, Guid b, Guid c, Guid d)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<Version> Work(Guid a, Guid b, Guid c, Guid d, CancellationToken cancel)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Version Work(Guid a, Guid b, Guid c, Guid d, Guid e)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<Version> Work(Guid a, Guid b, Guid c, Guid d, Guid e)")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<Version> Work(Guid a, Guid b, Guid c, Guid d, Guid e, CancellationToken cancel)")]
    public void TakesFunctionForNamedMethod(string values, string method) =>
        Assert.Empty(
            new CompilerErrors(
                new MethodRouteCode(values, method, "version => TypedResults.Ok(version.Major)")
            )
        );

    [Theory]
    [InlineData("", "OneOf<Version, bool> Work()", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("", "OneOf<Version, bool> Work()", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("", "OneOf<Version, bool> Work()", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("", "OneOf<Version, bool> Work()", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("", "OneOf<Version, bool> Work()", "TypedResults.Ok", "CS0619")]
    [InlineData("", "Task<OneOf<Version, bool>> Work()", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("", "Task<OneOf<Version, bool>> Work()", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("", "Task<OneOf<Version, bool>> Work()", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("", "Task<OneOf<Version, bool>> Work()", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("", "Task<OneOf<Version, bool>> Work()", "TypedResults.Ok", "CS0619")]
    [InlineData("", "Task<OneOf<Version, bool>> Work(CancellationToken cancel)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("", "Task<OneOf<Version, bool>> Work(CancellationToken cancel)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("", "Task<OneOf<Version, bool>> Work(CancellationToken cancel)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("", "Task<OneOf<Version, bool>> Work(CancellationToken cancel)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("", "Task<OneOf<Version, bool>> Work(CancellationToken cancel)", "TypedResults.Ok", "CS0619")]
    [InlineData("", "void Work()", "_ => TypedResults.NoContent()", "CS1660")]
    [InlineData("", "Task Work(CancellationToken cancel)", "_ => TypedResults.NoContent()", "CS1503", "CS1660")]
    [InlineData("new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, CancellationToken cancel)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, CancellationToken cancel)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, CancellationToken cancel)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, CancellationToken cancel)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, CancellationToken cancel)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\")", "void Work(Guid a)", "_ => TypedResults.NoContent()", "CS1929")]
    [InlineData("new RouteValue<Guid>(\"id\")", "Task Work(Guid a, CancellationToken cancel)", "_ => TypedResults.NoContent()", "CS1929")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, CancellationToken cancel)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, CancellationToken cancel)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, CancellationToken cancel)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, CancellationToken cancel)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, CancellationToken cancel)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "void Work(Guid a, Guid b)", "_ => TypedResults.NoContent()", "CS1929")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, CancellationToken cancel)", "_ => TypedResults.NoContent()", "CS1929")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, CancellationToken cancel)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, CancellationToken cancel)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, CancellationToken cancel)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, CancellationToken cancel)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, CancellationToken cancel)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "void Work(Guid a, Guid b, Guid c)", "_ => TypedResults.NoContent()", "CS1929")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, CancellationToken cancel)", "_ => TypedResults.NoContent()", "CS1929")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c, Guid d)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c, Guid d)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c, Guid d)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c, Guid d)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c, Guid d)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, CancellationToken cancel)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, CancellationToken cancel)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, CancellationToken cancel)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, CancellationToken cancel)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, CancellationToken cancel)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "void Work(Guid a, Guid b, Guid c, Guid d)", "_ => TypedResults.NoContent()", "CS1929")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, Guid d, CancellationToken cancel)", "_ => TypedResults.NoContent()", "CS1929")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "OneOf<Version, bool> Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, Guid e, CancellationToken cancel)", "version => TypedResults.Ok(version.Major)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, Guid e, CancellationToken cancel)", "_ => TypedResults.NoContent()", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, Guid e, CancellationToken cancel)", "versions => versions.Match<IResult>(version => TypedResults.Ok(version.Major), _ => TypedResults.Conflict())", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, Guid e, CancellationToken cancel)", "(OneOf<Version, bool> versions) => TypedResults.Ok(versions.Index)", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task<OneOf<Version, bool>> Work(Guid a, Guid b, Guid c, Guid d, Guid e, CancellationToken cancel)", "TypedResults.Ok", "CS0619")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "void Work(Guid a, Guid b, Guid c, Guid d, Guid e)", "_ => TypedResults.NoContent()", "CS1929")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "Task Work(Guid a, Guid b, Guid c, Guid d, Guid e, CancellationToken cancel)", "_ => TypedResults.NoContent()", "CS1929")]
    public void RefusesFunctionAtCompileTime(string values, string method, string function, params string[] errors) =>
        Assert.Equal(
            errors,
            new CompilerErrors(
                new MethodRouteCode(values, method, function)
            )
        );
}
