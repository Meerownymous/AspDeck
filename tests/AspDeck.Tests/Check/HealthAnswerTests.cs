using System.Collections.Concurrent;
using System.Net;
using AspDeck.Access;
using AspDeck.Check;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Logger;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace AspDeck.Tests.Check;

public sealed class HealthAnswerTests
{
    [Fact]
    public async Task AnswersWhileAppWorks()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Healthy"),
            await new HostAnswers(
                new TestedApp(new Routes(new Get("/health", new HealthAnswer())))
            ).Answer("/health")
        );
    }

    [Fact]
    public async Task AnswersCallerWithoutLoginOverHttpInEveryOrder()
    {
        const int PERMUTATIONS_OF_FOUR = 4 * 3 * 2;
        var answers = new List<Answer>();
        foreach (var ingredients in
            new AllPermutations<IIngredient>(
                new Https(),
                new Routes(
                    new Get("/health",
                        new HealthAnswer(new NamedCheck("database", () => true))
                    ).Unredirected()
                        .Unlimited(),
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                        new Get("/{page}", (string page) => page)
                    )
                ),
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new OnError(_ => Results.Text("Sorry"))
            )
        )
        {
            using var app = new TestedApp(ingredients);
            await app.StartAsync();
            answers.Add(
                await new RepeatingAnswers(3, new RunningAnswers(app))
                    .Answer("http://10.0.0.4/health")
            );
        }

        Assert.Equal(
            Enumerable.Repeat(new Answer(HttpStatusCode.OK, "Healthy"), PERMUTATIONS_OF_FOUR),
            answers
        );
    }

    [Fact]
    public async Task AsksForLoginInsideClosed()
    {
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                                new Get("/health", new HealthAnswer())
                            )
                        )
                    )
                ).Answer("/health")
            ).Status
        );
    }

    [Fact]
    public async Task AnswersEveryoneInsideOpenDespiteFallbackPolicy()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Healthy"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Open(
                            new EveryoneAccess(),
                            new Get("/health", new HealthAnswer())
                        ),
                        new Closed(
                            new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                            new Get("/orders", () => "Green tea")
                        )
                    ),
                    new AsIngredient(builder =>
                        builder.Services.AddAuthorization(options => options.FallbackPolicy = options.DefaultPolicy)
                    )
                )
            ).Answer("/health")
        );
    }

    [Theory]
    [InlineData("HEAD", "/health")]
    [InlineData("GET", "/health/")]
    [InlineData("GET", "/Health")]
    public async Task AnswersOtherSpellings(string method, string path)
    {
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await new HostAnswers(
                    new TestedApp(new Routes(new Get("/health", new HealthAnswer())))
                ).Answer(new HttpRequestMessage(new HttpMethod(method), path))
            ).Status
        );
    }

    [Theory]
    [InlineData("/health", HttpStatusCode.OK, "Healthy")]
    [InlineData("/health/database", HttpStatusCode.ServiceUnavailable, "Unhealthy")]
    [InlineData("/health/mail", HttpStatusCode.OK, "Healthy")]
    [InlineData("/health/tips", HttpStatusCode.OK, "Green tea")]
    public async Task AnswersEachPathByItsOwnChecks(string path, HttpStatusCode status, string text)
    {
        Assert.Equal(
            new Answer(status, text),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/health", new HealthAnswer()),
                        new RouteGroup("/health",
                            new Get("/database",
                                new HealthAnswer(new NamedCheck("state", () => false))
                            ),
                            new Get("/mail",
                                new HealthAnswer(new NamedCheck("state", () => true))
                            )
                        ),
                        new Get("/health/tips", () => "Green tea")
                    )
                )
            ).Answer(path)
        );
    }

    [Fact]
    public async Task Answers503IfCheckAnswersFalse()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.ServiceUnavailable, "Unhealthy"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/health",
                            new HealthAnswer(
                                new NamedCheck("disk", () => true),
                                new NamedCheck("database", _ => Task.FromResult(false))
                            )
                        )
                    )
                )
            ).Answer("/health")
        );
    }

    [Fact]
    public async Task HidesExceptionOfCheck()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.ServiceUnavailable, "Unhealthy"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/health",
                            new HealthAnswer(
                                new NamedCheck(
                                    "database",
                                    _ => throw new InvalidOperationException("No answer from db.shop.example")
                                )
                            )
                        )
                    )
                )
            ).Answer("/health")
        );
    }

    [Fact]
    public async Task Answers503IfCheckIgnoresItsStop()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.ServiceUnavailable, "Unhealthy"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/health",
                            new HealthAnswer(new NamedCheck("database", _ => new TaskCompletionSource<bool>().Task))
                        )
                    )
                )
            ).Answer("/health")
                .WaitAsync(new TimeSpan(0, 0, 30))
        );
    }

    [Fact]
    public async Task Answers503IfCheckBlocksItsThread()
    {
        using var never = new ManualResetEventSlim();
        try
        {
            Assert.Equal(
                new Answer(HttpStatusCode.ServiceUnavailable, "Unhealthy"),
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/health",
                                new HealthAnswer(
                                    new NamedCheck(
                                        "database",
                                        () =>
                                        {
                                            never.Wait();
                                            return true;
                                        }
                                    )
                                )
                            )
                        )
                    )
                ).Answer("/health")
                    .WaitAsync(new TimeSpan(0, 0, 30))
            );
        }
        finally
        {
            never.Set();
        }
    }

    [Fact]
    public async Task StopsSlowCheck()
    {
        var stopped = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new Get("/health",
                        new HealthAnswer(new NamedCheck("database", new WaitingHealthCheck(stopped)))
                    )
                )
            )
        ).Answer("/health");

        Assert.Null(
            await Record.ExceptionAsync(() =>
                stopped.Task
                    .WaitAsync(new TimeSpan(0, 0, 30))
            )
        );
    }

    [Theory]
    [InlineData("Health check database")]
    [InlineData("No answer from db.shop.example")]
    public async Task LogsException(string reason)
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
                    new Get("/health",
                        new HealthAnswer(
                            new NamedCheck(
                                "database",
                                _ => throw new InvalidOperationException("No answer from db.shop.example")
                            )
                        )
                    )
                )
            )
        ).Answer("/health");

        Assert.Contains(
            messages,
            message => message.StartsWith("Error") && message.Contains(reason)
        );
    }

    [Fact]
    public async Task LogsCheckThatAnswersFalse()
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
                    new Get("/health",
                        new HealthAnswer(new NamedCheck("database", () => false))
                    )
                )
            )
        ).Answer("/health");

        Assert.Contains(
            messages,
            message => message.StartsWith("Error: Health check database with status Unhealthy")
        );
    }

    [Fact]
    public async Task KeepsTimeLimitOfCheckOfAspNet()
    {
        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/health",
                                new HealthAnswer()
                                    .Within(TimeSpan.FromSeconds(20))
                            )
                        ),
                        new AsIngredient(builder =>
                            builder.Services
                                .AddHealthChecks()
                                .AddAsyncCheck(
                                    "queue",
                                    async () =>
                                    {
                                        await Task.Delay(1500);
                                        return HealthCheckResult.Healthy();
                                    },
                                    [],
                                    new TimeSpan(0, 0, 0, 0, 50)
                                )
                        )
                    )
                ).Answer("/health")
            ).Status
        );
    }

    [Fact]
    public async Task CountsChecksOfAspNet()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.ServiceUnavailable, "Unhealthy"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new Get("/health", new HealthAnswer())),
                    new AsIngredient(builder =>
                        builder.Services
                            .AddHealthChecks()
                            .AddCheck("queue", () => HealthCheckResult.Unhealthy())
                    )
                )
            ).Answer("/health")
        );
    }

    [Fact]
    public async Task Answers503IfCheckOfAspNetCannotBeMade()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.ServiceUnavailable, "Unhealthy"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new Get("/health", new HealthAnswer())),
                    new AsIngredient(builder =>
                        builder.Services
                            .AddHealthChecks()
                            .Add(
                                new HealthCheckRegistration(
                                    "queue",
                                    _ => throw new InvalidOperationException("No queue"),
                                    HealthStatus.Unhealthy,
                                    []
                                )
                            )
                    )
                )
            ).Answer("/health")
        );
    }

    [Fact]
    public async Task KeepsAnswerOutOfCaches()
    {
        using var app =
            new TestedApp(new Routes(new Get("/health", new HealthAnswer())));
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/health");

        Assert.True(response.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task RefusesHostOutsideAllowedHosts()
    {
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(new Get("/health", new HealthAnswer())),
                        new AsIngredient(builder =>
                            builder.Configuration.AddInMemoryCollection(
                                [new KeyValuePair<string, string?>("AllowedHosts", "shop.example")]
                            )
                        )
                    )
                ).Answer("http://10.0.0.4/health")
            ).Status
        );
    }

    [Fact]
    public async Task LeavesPostToOtherRoute()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Saved"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/health", new HealthAnswer()),
                        new Post("/health", () => "Saved")
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Post, "/health"))
        );
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/Health/")]
    public async Task RefusesOtherRouteAtItsPath(string path)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/health", new HealthAnswer()),
                    new Get(path, () => "Green tea")
                )
            );

        Assert.StartsWith(
            "The route GET /health belongs to a health answer",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesTwoAtOnePath()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/health", new HealthAnswer()),
                    new Get("/health", new HealthAnswer())
                )
            );

        Assert.StartsWith(
            "The route GET /health belongs to a health answer",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesTwoChecksOfOneName()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/health",
                        new HealthAnswer(
                            new NamedCheck("database", () => true),
                            new NamedCheck("database", () => true)
                        )
                    )
                )
            );

        Assert.Contains(
            "database",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("lambda with signal")]
    [InlineData("lambda without signal")]
    [InlineData("async lambda with signal")]
    [InlineData("async lambda without signal")]
    [InlineData("lambda that answers at once")]
    [InlineData("method with optional signal")]
    [InlineData("method without signal")]
    [InlineData("method that answers at once")]
    [InlineData("object")]
    public async Task TakesCheckAs(string form)
    {
        Task<bool> Answers(CancellationToken cancel = default) => Task.FromResult(false);
        Task<bool> AnswersSoon() => Task.FromResult(false);
        bool AnswersNow() => false;

        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/health",
                                new HealthAnswer(
                                    form switch
                                    {
                                        "lambda with signal" => new NamedCheck("database", cancel => Answers(cancel)),
                                        "lambda without signal" => new NamedCheck("database", () => AnswersSoon()),
                                        "async lambda with signal" =>
                                            new NamedCheck("database", async cancel => await Answers(cancel)),
                                        "async lambda without signal" =>
                                            new NamedCheck("database", async () => await AnswersSoon()),
                                        "lambda that answers at once" => new NamedCheck("database", () => AnswersNow()),
                                        "method with optional signal" => new NamedCheck("database", Answers),
                                        "method without signal" => new NamedCheck("database", AnswersSoon),
                                        "method that answers at once" => new NamedCheck("database", AnswersNow),
                                        _ => new NamedCheck("database", new AsHealthCheck(AnswersNow))
                                    }
                                )
                            )
                        )
                    )
                ).Answer("/health")
            ).Status
        );
    }

    [Theory]
    [InlineData(20, HttpStatusCode.ServiceUnavailable)]
    [InlineData(20_000, HttpStatusCode.OK)]
    public async Task GivesEachCheckItsLastTimeLimit(int milliseconds, HttpStatusCode status)
    {
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/health",
                                new HealthAnswer(new NamedCheck("database", new SlowHealthCheck()))
                                    .Within(TimeSpan.FromSeconds(1))
                                    .Within(TimeSpan.FromMilliseconds(milliseconds))
                            )
                        )
                    )
                ).Answer("/health")
            ).Status
        );
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(4_300_000_000)]
    public async Task RefusesUselessTime(long milliseconds)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/health",
                        new HealthAnswer(new NamedCheck("database", () => true))
                            .Within(TimeSpan.FromMilliseconds(milliseconds))
                    )
                )
            );

        Assert.StartsWith(
            "The route GET /health cannot be built. A health check cannot take ",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task SharesOneRunAmongRequestsAtTheSameTime()
    {
        const int ROUNDS = 20;
        const int REQUESTS = 8;
        var runs = new ConcurrentQueue<TaskCompletionSource<bool>>();
        var rounds = new List<string>();
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/health",
                        new HealthAnswer(
                            new NamedCheck(
                                "database",
                                _ =>
                                {
                                    var run = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                                    runs.Enqueue(run);
                                    return run.Task;
                                }
                            )
                        )
                    )
                ),
                new AsIngredient(Place.OnError, webApp => webApp.Use(async (HttpContext request, RequestDelegate next) =>
                {
                    var answer = next(request);
                    request.RequestServices
                        .GetRequiredService<CountdownEvent>()
                        .Signal();
                    await answer;
                })),
                new AsIngredient(builder => builder.Services.AddSingleton(new CountdownEvent(REQUESTS)))
            );
        await app.StartAsync();
        var arrivals = app.Services.GetRequiredService<CountdownEvent>();
        foreach (var _ in Enumerable.Range(0, ROUNDS))
        {
            arrivals.Reset();
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var answers =
                Enumerable.Range(0, REQUESTS)
                    .Select(async _ =>
                    {
                        await gate.Task;
                        return await new RunningAnswers(app)
                            .Answer("/health");
                    }).ToArray();
            gate.SetResult();
            arrivals.Wait(new TimeSpan(0, 0, 10));
            while (runs.IsEmpty)
                await Task.Delay(1);
            var runCount = runs.Count;
            while (runs.TryDequeue(out var run))
                run.SetResult(true);
            var statuses =
                (await Task.WhenAll(answers))
                    .Select(answer => answer.Status)
                    .Distinct();
            rounds.Add($"{runCount} run: {string.Join(", ", statuses)}");
        }

        Assert.Equal(
            Enumerable.Repeat("1 run: OK", ROUNDS),
            rounds
        );
    }

    [Fact]
    public async Task GoesOnForOthersIfOneCallerLeaves()
    {
        var runs = new ConcurrentQueue<string>();
        var run = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var begun = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/health",
                        new HealthAnswer(
                            new NamedCheck(
                                "database",
                                cancel =>
                                {
                                    runs.Enqueue("run");
                                    begun.TrySetResult();
                                    return run.Task.WaitAsync(cancel);
                                }
                            )
                        ).Within(TimeSpan.FromSeconds(30))
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var leaving = new CancellationTokenSource();
        var first = client.GetAsync("/health", leaving.Token);
        await begun.Task;
        var second =
            new RunningAnswers(app)
                .Answer("/health");
        await leaving.CancelAsync();
        await Record.ExceptionAsync(() => first);
        run.SetResult(true);

        Assert.Equal(
            (new Answer(HttpStatusCode.OK, "Healthy"), 1),
            (await second, runs.Count)
        );
    }

    [Fact]
    public async Task StartsHangingCheckAgainOnceItEnds()
    {
        var hanging = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        var runs = new ConcurrentQueue<string>();
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/health",
                        new HealthAnswer(
                            new NamedCheck(
                                "database",
                                () =>
                                {
                                    runs.Enqueue("run");
                                    return hanging.Task;
                                }
                            )
                        ).Within(TimeSpan.FromMilliseconds(50))
                    )
                )
            );
        await app.StartAsync();
        var answers = new RunningAnswers(app);
        await new RepeatingAnswers(3, answers)
            .Answer("/health");
        var runsWhileHanging = runs.Count;
        hanging.SetResult(true);
        var tries = 0;
        while ((await answers.Answer("/health")).Status != HttpStatusCode.OK && tries++ < 100)
            await Task.Delay(20);

        Assert.Equal((1, 2), (runsWhileHanging, runs.Count));
    }

    [Fact]
    public async Task GivesDegradedOfAspNet200()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Degraded"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new Get("/health", new HealthAnswer())),
                    new AsIngredient(builder =>
                        builder.Services
                            .AddHealthChecks()
                            .AddCheck("queue", () => HealthCheckResult.Degraded())
                    )
                )
            ).Answer("/health")
        );
    }

    [Fact]
    public async Task CountsChecksOfAspNetAtEachPath()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/health", new HealthAnswer()),
                    new Get("/ready", new HealthAnswer())
                ),
                new AsIngredient(builder =>
                    builder.Services
                        .AddHealthChecks()
                        .AddCheck("queue", () => HealthCheckResult.Unhealthy())
                )
            );
        await app.StartAsync();
        var answers = new List<Answer>();
        foreach (var path in new[] { "/health", "/ready" })
            answers.Add(
                await new RunningAnswers(app)
                    .Answer(path)
            );

        Assert.Equal(
            Enumerable.Repeat(new Answer(HttpStatusCode.ServiceUnavailable, "Unhealthy"), 2),
            answers
        );
    }
}
