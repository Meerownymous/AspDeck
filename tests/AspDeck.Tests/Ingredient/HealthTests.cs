using System.Collections.Concurrent;
using System.Net;
using AspDeck.Check;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Check;
using AspDeck.Tests.Logger;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Hosting;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class HealthTests
{
    [Fact]
    public async Task AnswersWhileAppWorks()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Healthy"),
            await new HostAnswers(
                new TestedApp(
                    new Health(),
                    new Routes(new Get("/orders", () => "Green tea"))
                )
            ).Answer("/health")
        );
    }

    [Fact]
    public async Task AnswersCallerWithoutLoginInEveryOrder()
    {
        const int PERMUTATIONS_OF_FIVE = 5 * 4 * 3 * 2;
        var answers = new List<Answer>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new Health("database", () => true),
                new Https(),
                new Routes(
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                        new Get("/{page}", (string page) => page)
                    )
                ),
                new AsIngredient(builder =>
                    builder.Services.AddAuthorization(options => options.FallbackPolicy = options.DefaultPolicy)
                ),
                new AsIngredient(
                    Place.BeforeFiles,
                    app => app.Run(request => request.Response.WriteAsync("Closed for today"))
                )
            )
        )
            answers.Add(
                await new HostAnswers(new TestedApp(ingredients))
                    .Answer("http://10.0.0.4/health")
            );

        Assert.Equal(
            Enumerable.Repeat(new Answer(HttpStatusCode.OK, "Healthy"), PERMUTATIONS_OF_FIVE),
            answers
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
                    new TestedApp(new Health())
                ).Answer(
                    new HttpRequestMessage(new HttpMethod(method), path)
                )
            ).Status
        );
    }

    [Fact]
    public async Task LeavesLongerPathToRoutes()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new HostAnswers(
                new TestedApp(
                    new Health(),
                    new Routes(new Get("/health/tips", () => "Green tea"))
                )
            ).Answer("/health/tips")
        );
    }

    [Fact]
    public async Task Answers503IfCheckAnswersFalse()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.ServiceUnavailable, "Unhealthy"),
            await new HostAnswers(
                new TestedApp(
                    new Health(
                        new AsHealthCheck("disk", () => true),
                        new AsHealthCheck("database", _ => Task.FromResult(false))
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
                    new Health(
                        "database",
                        _ => throw new InvalidOperationException("No answer from db.shop.example")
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
                    new Health("database", _ => new TaskCompletionSource<bool>().Task)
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
                        new Health(
                            "database",
                            () =>
                            {
                                never.Wait();
                                return true;
                            }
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
                new Health(new WaitingHealthCheck(stopped))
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
                new Health(
                    "database",
                    _ => throw new InvalidOperationException("No answer from db.shop.example")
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
                new Health("database", () => false)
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
                        new Health(),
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
                    new Health(),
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
                    new Health(),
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
        using var app = new TestedApp(new Health());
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
                        new Health(),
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
    public async Task LeavesPostToRoutes()
    {
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Saved"),
            await new HostAnswers(
                new TestedApp(
                    new Health(),
                    new Routes(new Post("/health", () => "Saved"))
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/health")
            )
        );
    }

    [Theory]
    [InlineData("/health/{id?}")]
    [InlineData("/health/{**rest}")]
    [InlineData("/health/{id=tea}")]
    public async Task RefusesRouteThatAlsoAnswersPath(string pattern)
    {
        using var app =
            new TestedApp(
                new Health(),
                new Routes(new Get(pattern, () => "Green tea"))
            );

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync());
    }

    [Fact]
    public async Task RefusesRouteWithSamePath()
    {
        using var app =
            new TestedApp(
                new Health(),
                new Routes(
                    new RouteGroup("/Health", new Get("/", () => "Green tea"))
                )
            );

        Assert.Contains(
            "answers /health, and Health answers it first",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesRouteAddedWithoutRoutes()
    {
        using var app =
            new TestedApp(
                new AsIngredient(Place.Routes, webApp => webApp.Map("/health", () => "Green tea")),
                new Health()
            );

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync());
    }

    [Fact]
    public async Task RefusesSecondOne()
    {
        using var app = new TestedApp(new Health(), new Health());

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync());
    }

    [Fact]
    public async Task RefusesTwoChecksOfOneName()
    {
        using var app =
            new TestedApp(
                new Health(
                    new AsHealthCheck("database", () => true),
                    new AsHealthCheck("database", () => true)
                )
            );

        Assert.Contains(
            "database",
            (await Assert.ThrowsAsync<ArgumentException>(() => app.StartAsync())).Message
        );
    }
}
