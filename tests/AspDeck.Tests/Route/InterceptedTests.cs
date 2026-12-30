using System.Collections.Concurrent;
using System.Net;
using System.Net.Http.Json;
using AspDeck.Feature;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Eluvion;
using AspDeck.Tests.Host;
using AspDeck.Tests.Logger;
using AspDeck.Tests.Login;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class InterceptedTests
{
    [Theory]
    [InlineData("/report", "note starts, note ends with 200")]
    [InlineData("/shop/teas", "note starts, note ends with 200")]
    [InlineData("/orders/7", "note starts, note ends with 200")]
    [InlineData("/products", "")]
    [InlineData("/shop/unknown", "")]
    public async Task RunsForItsRoutesAlone(string path, string expectedNotes)
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new StatusNotingRoute(
                        "note",
                        notes,
                        new Get("/report", () => "3 euros"),
                        new RouteGroup("/shop", new Get("/teas", () => "Green tea")),
                        new OrderRoutes()
                    ),
                    new Get("/products", () => "Teas")
                )
            )
        ).Answer(path);

        Assert.Equal(
            expectedNotes,
            string.Join(", ", notes)
        );
    }

    [Fact]
    public async Task LeavesAnswerOfRouteAsItIs() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Order 7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new StatusNotingRoute("note", new ConcurrentQueue<string>(), new OrderRoutes())
                    )
                )
            ).Answer("/orders/7")
        );

    [Theory]
    [InlineData(true, HttpStatusCode.OK, "Order 7")]
    [InlineData(false, HttpStatusCode.ServiceUnavailable, "We are closed.")]
    public async Task AnswersByItself(bool isOpen, HttpStatusCode status, string text) =>
        Assert.Equal(
            new Answer(status, text),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Intercepted(
                            (context, next) =>
                                isOpen
                                    ? next(context)
                                    : Results.Text("We are closed.", statusCode: 503)
                                        .ExecuteAsync(context),
                            new OrderRoutes()
                        )
                    )
                )
            ).Answer("/orders/7")
        );

    [Fact]
    public async Task RunsOuterOneFirst()
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new StatusNotingRoute(
                        "outer",
                        notes,
                        new RouteGroup("/shop",
                            new StatusNotingRoute("inner", notes, new OrderRoutes())
                        )
                    )
                )
            )
        ).Answer("/shop/orders/7");

        Assert.Equal(
            ["outer starts", "inner starts", "inner ends with 200", "outer ends with 200"],
            notes
        );
    }

    [Theory]
    [InlineData("around", "milk", "")]
    [InlineData("inside", "milk", "")]
    [InlineData("around", "tea", "note starts, note ends with 200")]
    [InlineData("inside", "tea", "note starts, note ends with 200")]
    public async Task RunsBehindLogin(string position, string password, string expectedNotes)
    {
        var notes = new ConcurrentQueue<string>();
        var login = new AttemptNotingLogin(new ConcurrentQueue<string>());
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    position == "around"
                        ? new StatusNotingRoute("note", notes, new Closed(login, new OrderRoutes()))
                        : new Closed(login, new StatusNotingRoute("note", notes, new OrderRoutes()))
                )
            )
        ).Answer(
            new HttpRequestMessage(HttpMethod.Get, "/orders/7") { Headers = { { "Password", password } } }
        );

        Assert.Equal(
            expectedNotes,
            string.Join(", ", notes)
        );
    }

    [Fact]
    public async Task LeavesPathsOfLoginAlone()
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new StatusNotingRoute(
                        "note",
                        notes,
                        new Closed(
                            new RouteBringingLogin(new Get("/login", () => "Hello")),
                            new OrderRoutes()
                        )
                    )
                )
            )
        ).Answer("/login");

        Assert.Empty(notes);
    }

    [Theory]
    [InlineData("around")]
    [InlineData("inside")]
    public async Task RunsBehindLimit(string position)
    {
        var notes = new ConcurrentQueue<string>();
        var span = TimeSpan.FromMinutes(1);
        using var app =
            new TestedApp(
                new Routes(
                    position == "around"
                        ? new StatusNotingRoute(
                            "note",
                            notes,
                            new OrderRoutes()
                                .Limited(1, span)
                        )
                        : new StatusNotingRoute("note", notes, new OrderRoutes())
                            .Limited(1, span)
                )
            );
        await app.StartAsync();
        await new RepeatingAnswers(3, new RunningAnswers(app))
            .Answer("/orders/7");

        Assert.Equal(["note starts", "note ends with 200"], notes);
    }

    [Theory]
    [InlineData("GET", "/orders/seven")]
    [InlineData("POST", "/orders")]
    public async Task SeesRequestThatRouteRefuses(string method, string path)
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new StatusNotingRoute("note", notes, new OrderRoutes())
                )
            )
        ).Answer(
            new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(new { }) }
        );

        Assert.Equal(["note starts", "note ends with 400"], notes);
    }

    [Theory]
    [InlineData("/orders/7", "application/json", HttpStatusCode.MethodNotAllowed)]
    [InlineData("/orders", "text/plain", HttpStatusCode.UnsupportedMediaType)]
    public async Task MissesRequestThatNoRouteTakes(string path, string format, HttpStatusCode status)
    {
        var notes = new ConcurrentQueue<string>();

        Assert.Equal(
            (status, 0),
            (
                (
                    await new HostAnswers(
                        new TestedApp(
                            new Routes(
                                new StatusNotingRoute("note", notes, new OrderRoutes())
                            )
                        )
                    ).Answer(
                        new HttpRequestMessage(HttpMethod.Post, path) { Content = new StringContent("{}", null, format) }
                    )
                ).Status,
                notes.Count
            )
        );
    }

    [Fact]
    public async Task RunsBehindRequestCheck()
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new AllowedRequests(_ => false),
                new Routes(
                    new StatusNotingRoute("note", notes, new OrderRoutes())
                )
            )
        ).Answer(
            new HttpRequestMessage(HttpMethod.Post, "/orders")
            {
                Content = JsonContent.Create(new NewOrder("Green tea")),
                Headers = { { "Sec-Fetch-Site", "cross-site" } }
            }
        );

        Assert.Empty(notes);
    }

    [Fact]
    public async Task HandsExceptionOfRouteOn()
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new Intercepted(
                        async (context, next) =>
                        {
                            try
                            {
                                await next(context);
                            }
                            catch (InvalidOperationException exception)
                            {
                                notes.Enqueue(exception.Message);
                                throw;
                            }
                        },
                        new Get("/orders", string () => throw new InvalidOperationException("sold out"))
                    )
                )
            )
        ).Answer("/orders");

        Assert.Equal(["sold out"], notes);
    }

    [Fact]
    public async Task LetsNoShortCircuitIntoClosed()
    {
        var notes = new ConcurrentQueue<string>();
        var answer =
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new StatusNotingRoute(
                            "note",
                            notes,
                            new Closed(
                                new AttemptNotingLogin(new ConcurrentQueue<string>()),
                                new AsRoute(
                                    _ => { },
                                    endpoints =>
                                        endpoints
                                            .MapGet("/orders", () => "Green tea")
                                            .ShortCircuit()
                                )
                            )
                        )
                    )
                )
            ).Answer("/orders");

        Assert.Equal(
            "note starts, then InternalServerError",
            $"{string.Join(", ", notes)}, then {answer.Status}"
        );
    }

    [Fact]
    public async Task LogsStatusOfAnswer()
    {
        var messages = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new MessageNotingLogger(messages))
                    )
                ),
                new Routes(
                    new StatusLoggingRoutes(
                        new Get("/orders", () => TypedResults.NotFound())
                    )
                )
            )
        ).Answer("/orders");

        Assert.Contains("Information: The answer has the status 404. ", messages);
    }

    [Fact]
    public async Task RefusesHandOverToController()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new StatusNotingRoute(
                        "note",
                        new ConcurrentQueue<string>(),
                        new AsRoute(
                            builder => builder.Services.AddControllers(),
                            endpoints => endpoints.MapFallbackToController("Index", "Orders")
                        )
                    )
                )
            );

        Assert.Contains(
            "is in a block Intercepted and hands its requests to another endpoint",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task SetsHeaderOfItsRoutes()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Intercepted(
                        (context, next) =>
                        {
                            context.Response.Headers.CacheControl = "no-store";
                            return next(context);
                        },
                        new OrderRoutes()
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var answer = await client.GetAsync("/orders/7");

        Assert.Equal("no-store", $"{answer.Headers.CacheControl}");
    }

    [Theory]
    [InlineData("/report", 2)]
    [InlineData("/orders/7", 2)]
    [InlineData("/values/orders/7", 2)]
    [InlineData("/two/0", 2)]
    [InlineData("/list", 2)]
    [InlineData("/written", 2)]
    [InlineData("/products", 0)]
    [InlineData("/orders/7/unknown", 0)]
    public async Task RunsFilterForItsRoutesAlone(string path, int expectedNotes)
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new Intercepted(
                        new CallNotingFilter("filter", notes),
                        new Get("/report", () => "3 euros"),
                        new OrderRoutes(),
                        new RouteGroup("/values", new ValueTakingOrderRoutes()),
                        new CaseAnswerRoutes(),
                        new Get("/list", new[] { "Green tea" }.ToAsyncEnumerable()),
                        new AsRoute(
                            _ => { },
                            endpoints => endpoints.MapGet("/written", context => context.Response.WriteAsync("Tea"))
                        )
                    ),
                    new Get("/products", () => "Teas")
                )
            )
        ).Answer(path);

        Assert.Equal(expectedNotes, notes.Count);
    }

    [Theory]
    [InlineData("function", "7", HttpStatusCode.OK, "Green tea")]
    [InlineData("function", "", HttpStatusCode.BadRequest, "\"The key is missing.\"")]
    [InlineData("taking", "7", HttpStatusCode.OK, "\"Green tea\"")]
    [InlineData("taking", "", HttpStatusCode.BadRequest, "\"The key is missing.\"")]
    public async Task LetsFilterAnswer(string form, string key, HttpStatusCode status, string text)
    {
        var request =
            new HttpRequestMessage(HttpMethod.Post, "/orders")
            {
                Content = JsonContent.Create(new NewOrder("Green tea"))
            };
        if (key != "")
            request.Headers.Add("Idempotency-Key", key);

        Assert.Equal(
            new Answer(status, text),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Intercepted(
                            new IdempotencyKeyRequiringFilter(),
                            form == "taking" ? new ValueTakingOrderRoutes() : new OrderRoutes()
                        )
                    )
                )
            ).Answer(request)
        );
    }

    [Theory]
    [InlineData("function", "NewOrder { Item = Green tea }")]
    [InlineData("taking", "Microsoft.AspNetCore.Http.DefaultHttpContext")]
    public async Task ShowsFilterArgumentsOfFunction(string form, string expectedArguments)
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new Intercepted(
                        new CallNotingFilter("filter", notes),
                        form == "taking" ? new ValueTakingOrderRoutes() : new OrderRoutes()
                    )
                )
            )
        ).Answer(
            new HttpRequestMessage(HttpMethod.Post, "/orders")
            {
                Content = JsonContent.Create(new NewOrder("Green tea"))
            }
        );

        Assert.Equal($"filter starts with {expectedArguments}", notes.First());
    }

    [Theory]
    [InlineData("function", "POST", "/orders", 0)]
    [InlineData("function", "GET", "/orders/seven", 2)]
    [InlineData("taking", "POST", "/orders", 2)]
    [InlineData("taking", "GET", "/orders/seven", 2)]
    public async Task RunsFilterUnlessFunctionLacksItsBody(
        string form,
        string method,
        string path,
        int expectedNotes
    )
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new Intercepted(
                        new CallNotingFilter("filter", notes),
                        form == "taking" ? new ValueTakingOrderRoutes() : new OrderRoutes()
                    )
                )
            )
        ).Answer(
            new HttpRequestMessage(new HttpMethod(method), path) { Content = JsonContent.Create(new { }) }
        );

        Assert.Equal(expectedNotes, notes.Count);
    }

    [Fact]
    public async Task RunsOuterFilterFirst()
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new Intercepted(
                        new CallNotingFilter("outer", notes),
                        new RouteGroup("/shop",
                            new Intercepted(new CallNotingFilter("inner", notes), new OrderRoutes())
                        )
                    )
                )
            )
        ).Answer("/shop/orders/7");

        Assert.Equal(
            ["outer starts with 7", "inner starts with 7", "inner ends with Order 7", "outer ends with Order 7"],
            notes
        );
    }

    [Theory]
    [InlineData("around")]
    [InlineData("inside")]
    public async Task RunsFunctionAheadOfFilter(string position)
    {
        var notes = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    position == "around"
                        ? new StatusNotingRoute(
                            "function",
                            notes,
                            new Intercepted(new CallNotingFilter("filter", notes), new OrderRoutes())
                        )
                        : new Intercepted(
                            new CallNotingFilter("filter", notes),
                            new StatusNotingRoute("function", notes, new OrderRoutes())
                        )
                )
            )
        ).Answer("/orders/7");

        Assert.Equal(
            [
                "function starts",
                "filter starts with 7",
                "filter ends with Order 7",
                "function ends with 200"
            ],
            notes
        );
    }

    [Theory]
    [InlineData("around", "milk", 0)]
    [InlineData("inside", "milk", 0)]
    [InlineData("around", "tea", 2)]
    [InlineData("inside", "tea", 2)]
    public async Task RunsFilterBehindLogin(string position, string password, int expectedNotes)
    {
        var notes = new ConcurrentQueue<string>();
        var filter = new CallNotingFilter("filter", notes);
        var login = new AttemptNotingLogin(new ConcurrentQueue<string>());
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    position == "around"
                        ? new Intercepted(filter, new Closed(login, new OrderRoutes()))
                        : new Closed(login, new Intercepted(filter, new OrderRoutes()))
                )
            )
        ).Answer(
            new HttpRequestMessage(HttpMethod.Get, "/orders/7") { Headers = { { "Password", password } } }
        );

        Assert.Equal(expectedNotes, notes.Count);
    }

    [Theory]
    [InlineData("around")]
    [InlineData("inside")]
    [InlineData("app")]
    public async Task RunsFilterBehindLimit(string position)
    {
        var notes = new ConcurrentQueue<string>();
        var filter = new CallNotingFilter("filter", notes);
        var span = TimeSpan.FromMinutes(1);
        using var app =
            new TestedApp(
                new RequestLimit(position == "app" ? 1 : int.MaxValue, span),
                new Routes(
                    position switch
                    {
                        "around" => new Intercepted(filter, new Limited(1, span, new OrderRoutes())),
                        "inside" => new Limited(1, span, new Intercepted(filter, new OrderRoutes())),
                        _ => new Intercepted(filter, new OrderRoutes())
                    }
                )
            );
        await app.StartAsync();
        await new RepeatingAnswers(3, new RunningAnswers(app))
            .Answer("/orders/7");

        Assert.Equal(["filter starts with 7", "filter ends with Order 7"], notes);
    }

    [Fact]
    public async Task RefusesRouteThatRunsNoFilter()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Intercepted(
                        new IdempotencyKeyRequiringFilter(),
                        new AsRoute(
                            _ => { },
                            endpoints =>
                                endpoints.DataSources.Add(
                                    new DefaultEndpointDataSource(
                                        new RouteEndpointBuilder(
                                            _ => Task.CompletedTask,
                                            RoutePatternFactory.Parse("/teas.txt"),
                                            0
                                        ).Build()
                                    )
                                )
                        )
                    )
                )
            );

        Assert.Equal(
            "The route /teas.txt is in a block Intercepted with a filter, and could answer without it. "
            + "Hand the block a function: (context, next) => …",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesControllerBehindFilter()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Intercepted(
                        new IdempotencyKeyRequiringFilter(),
                        new AsRoute(
                            _ => { },
                            endpoints =>
                                endpoints
                                    .MapGet("/tea", () => "Green tea")
                                    .WithMetadata(new ActionDescriptor())
                        )
                    )
                )
            );

        Assert.Contains(
            "The route /tea is in a block Intercepted with a filter, and could answer without it.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesRouteThatReplacesItsFunction()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Intercepted(
                        new IdempotencyKeyRequiringFilter(),
                        new Get("/tea",
                            new AsHttpAnswer(
                                () => "Green tea",
                                endpoint =>
                                    endpoint.Add(builder =>
                                        builder.RequestDelegate = context => context.Response.WriteAsync("Black tea")
                                    )
                            )
                        )
                    )
                )
            );

        Assert.Contains(
            "The route /tea is in a block Intercepted with a filter, and could answer without it.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesHandOverBehindFilter()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Intercepted(
                        new IdempotencyKeyRequiringFilter(),
                        new AsRoute(
                            builder => builder.Services.AddControllers(),
                            endpoints => endpoints.MapFallbackToController("Index", "Orders")
                        )
                    )
                )
            );

        Assert.Contains(
            "is in a block Intercepted and hands its requests to another endpoint",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
