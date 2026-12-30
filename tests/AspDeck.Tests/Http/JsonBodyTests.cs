using System.Net;
using System.Net.Http.Json;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.OpenApi;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Eluvion;
using AspDeck.Tests.Login;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Todos;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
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
                    .Responding(todo => todo, new Ok200())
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
                                .Responding(todo => todo, new Ok200())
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
                                .Responding(todo => todo, new Ok200())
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
                            .Responding(todo => todo, new Ok200())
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
                        .Responding((_, todo) => todo, new Ok200())
                )
            );

        Assert.Equal(
            "The route POST /todos cannot be built. It takes the body twice. Take one record with all its values.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [ClassData(typeof(BodyTakingRoutes))]
    public async Task RefusesMethodWithoutBodyBeforeStart(string methodAndPath, IRoute route)
    {
        using var app =
            new TestedApp(
                new Routes(route)
            );

        Assert.Equal(
            $"The route {methodAndPath} cannot be built. It takes a JsonBody, and {methodAndPath.Split(' ')[0]} reads no body. "
            + "Take values of the path or the query, or use Post, Put or Patch.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("PATCH")]
    [InlineData("QUERY")]
    public async Task ReadsBodyOfOtherMethod(string method) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, """{"title":"Buy tea"}"""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new HttpMethodRoute(method, "/todos",
                            new WishNoting<NewTodo>([])
                                .Taking(new JsonBody<NewTodo>())
                                .Responding(new Ok200(), new NotFound404())
                        )
                    )
                )
            ).Answer(
                new HttpRequestMessage(new HttpMethod(method), "/todos")
                {
                    Content = new StringContent("""{"title":"Buy tea"}""", null, "application/json")
                }
            )
        );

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
                                .Responding((_, id) => id, new NoContent204()),
                        ["path first"] =
                            new Put("/todos/{id}")
                                .Taking(new RouteValue<int>("id"), new JsonBody<NewTodo>())
                                .Responding((id, _) => id, new NoContent204())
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
                        .Responding(todo => todo, new Created201()),
                    "paths",
                    "/todos",
                    "post",
                    "requestBody"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("""{"kilograms":2,"address":{"town":"Bern"},"items":[{"count":1}]}""")]
    [InlineData("""{"kilograms":0,"address":{"town":"Bern"},"items":[]}""")]
    [InlineData("""{"kilograms":2,"address":{"town":"Bern upon the river"},"items":[{"count":0}]}""")]
    [InlineData("""{"kilograms":1,"address":{"town":"Bern"},"items":[{"count":1},{"count":1}]}""")]
    [InlineData("""{"kilograms":0}""")]
    public async Task ValidatesAsFunctionWithRecord(string body)
    {
        var routes = new Routes(new ParcelRoutes([]));
        var expected =
            await new PostedParcelAnswers(body, new ParameterValidation(), routes)
                .Answer("/function");

        Assert.Equal(
            expected,
            await new PostedParcelAnswers(body, new ParameterValidation(), routes)
                .Answer("/method")
        );
    }

    [Theory]
    [InlineData("/method", "/function")]
    [InlineData("/use-case", "/function")]
    [InlineData("/shops/7/method", "/shops/7/function")]
    [InlineData("/shops/7/use-case", "/shops/7/function")]
    [InlineData("/group/7/method", "/group/function")]
    [InlineData("/group/7/use-case", "/group/function")]
    public async Task ShapesValidationErrorsAsFunctionDoes(string path, string functionPath)
    {
        var ingredients =
            new IIngredient[]
            {
                new ParameterValidation(),
                new AsIngredient(builder =>
                    builder.Services.AddProblemDetails(options =>
                        options.CustomizeProblemDetails = problem =>
                        {
                            problem.HttpContext.Response.StatusCode = 422;
                            problem.ProblemDetails.Title = "Look again.";
                            problem.ProblemDetails.Extensions.Clear();
                        }
                    )
                ),
                new Routes(new ParcelRoutes([]))
            };
        var expected =
            await new PostedParcelAnswers(ingredients)
                .Answer(functionPath);

        Assert.Equal(
            expected,
            await new PostedParcelAnswers(ingredients)
                .Answer(path)
        );
    }

    [Theory]
    [InlineData("/method")]
    [InlineData("/use-case")]
    [InlineData("/shops/7/method")]
    [InlineData("/shops/7/use-case")]
    [InlineData("/group/7/method")]
    [InlineData("/group/7/use-case")]
    public async Task RefusesInvalidBodyBeforeMethod(string path)
    {
        var notes = new List<NewParcel>();
        await new PostedParcelAnswers(
            new ParameterValidation(),
            new Routes(new ParcelRoutes(notes))
        ).Answer(path);

        Assert.Empty(notes);
    }

    [Theory]
    [InlineData("/method")]
    [InlineData("/use-case")]
    public async Task HandsOverInvalidBodyWithoutValidation(string path)
    {
        var notes = new List<NewParcel>();
        await new PostedParcelAnswers(
            new Routes(new ParcelRoutes(notes))
        ).Answer(path);

        Assert.Single(notes);
    }

    [Theory]
    [InlineData("/method")]
    [InlineData("/use-case")]
    public async Task HandsOverInvalidBodyInUnvalidatedGroup(string path)
    {
        var notes = new List<NewParcel>();
        await new PostedParcelAnswers(
            new ParameterValidation(),
            new Routes(
                new UnvalidatedRoute(new ParcelRoutes(notes))
            )
        ).Answer(path);

        Assert.Single(notes);
    }

    [Fact]
    public async Task HandsOverInvalidBodyIfAnswerDisablesValidation()
    {
        var notes = new List<NewParcel>();
        await new PostedParcelAnswers(
            new ParameterValidation(),
            new Routes(
                new Post("/parcels",
                    new UnvalidatedHttpAnswer(
                        new WishNoting<NewParcel>(notes)
                            .Taking(new JsonBody<NewParcel>())
                            .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
                    )
                )
            )
        ).Answer("/parcels");

        Assert.Single(notes);
    }

    [Fact]
    public async Task ValidatesBehindFilterOfEndpoint()
    {
        var started = new List<bool>();
        var answer =
            new WishNoting<NewParcel>([])
                .Taking(new JsonBody<NewParcel>())
                .Responding(TypedResults.Ok, _ => TypedResults.NotFound());
        await new PostedParcelAnswers(
            new ParameterValidation(),
            new Routes(
                new Post("/parcels",
                    new AsHttpAnswer(
                        answer.Function(),
                        endpoint =>
                        {
                            answer.Configure(endpoint);
                            endpoint.AddEndpointFilter(async (context, next) =>
                            {
                                var result = await next(context);
                                started.Add(context.HttpContext.Response.HasStarted);
                                return result;
                            });
                        }
                    )
                )
            )
        ).Answer("/parcels");

        Assert.Equal([true], started);
    }

    [Fact]
    public async Task NamesItemOfListByBody() =>
        Assert.Contains(
            """
            "errors":{"body[1].Kilograms":["The field Kilograms must be between 1 and 30."]}
            """,
            (
                await new PostedParcelAnswers(
                    """
                    [
                        {"kilograms":2,"address":{"town":"Bern"},"items":[]},
                        {"kilograms":0,"address":{"town":"Bern"},"items":[]}
                    ]
                    """,
                    new ParameterValidation(),
                    new Routes(
                        new Post("/parcels")
                            .Taking(new JsonBody<NewParcel[]>())
                            .Responding(parcels => parcels.Length, new Ok200())
                    )
                ).Answer("/parcels")
            ).Body
        );

    [Fact]
    public async Task NamesItemInsideRecord() =>
        Assert.Contains(
            """
            "errors":{"Items[1].Count":["The field Count must be between 1 and 9."]}
            """,
            (
                await new PostedParcelAnswers(
                    """{"kilograms":2,"address":{"town":"Bern"},"items":[{"count":1},{"count":0}]}""",
                    new ParameterValidation(),
                    new Routes(new ParcelRoutes([]))
                ).Answer("/method")
            ).Body
        );

    [Fact]
    public async Task ValidatesBesideUser()
    {
        var notes = new List<NewParcel>();
        await new PostedParcelAnswers(
            new TestLogin("ben"),
            new ParameterValidation(),
            new Routes(
                new Closed(
                    new CookieReadingLogin(),
                    new Post("/parcels")
                        .Taking(new LoggedInUser(), new JsonBody<NewParcel>())
                        .Responding(
                            (_, parcel) =>
                            {
                                notes.Add(parcel);
                                return parcel;
                            },
                            new Ok200()
                        )
                )
            )
        ).Answer("/parcels");

        Assert.Empty(notes);
    }

    [Fact]
    public async Task NamesFormatOfValidationErrorsAsFunctionDoes()
    {
        using var app =
            new TestedApp(
                new ParameterValidation(),
                new Routes(new ParcelRoutes([]))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        var parcel = new NewParcel(0, new ParcelAddress("Bern"), []);
        using var expected = await client.PostAsJsonAsync("/function", parcel);
        using var response = await client.PostAsJsonAsync("/method", parcel);

        Assert.Equal(expected.Content.Headers.ContentType, response.Content.Headers.ContentType);
    }

    [Theory]
    [InlineData("/function")]
    [InlineData("/method")]
    public async Task LeavesUnmarkedRecordUnvalidated(string path) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, """{"kilograms":0}"""),
            await new PostedParcelAnswers(
                """{"kilograms":0}""",
                new ParameterValidation(),
                new Routes(
                    new Post("/function", (UnmarkedParcel parcel) => parcel),
                    new Post("/method")
                        .Taking(new JsonBody<UnmarkedParcel>())
                        .Responding(parcel => parcel, new Ok200())
                )
            ).Answer(path)
        );
}
