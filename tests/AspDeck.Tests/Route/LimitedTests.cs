using System.Collections.Concurrent;
using System.Net;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Limit;
using AspDeck.Tests.Login;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class LimitedTests
{
    [Fact]
    public async Task SharesOneCountAmongItsRoutes()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Limited(
                        2,
                        TimeSpan.FromMinutes(1),
                        new Get("/login", () => "Hello"),
                        new RouteGroup("/shop", new Get("/orders", () => "Green tea"))
                    ),
                    new Limited(
                        1,
                        TimeSpan.FromMinutes(1),
                        new Get("/report", () => "3 euros")
                    ),
                    new Get("/products", () => "Teas")
                )
            );
        await app.StartAsync();
        var statuses = new List<int>();
        foreach (
            var path in
            new[] { "/login", "/shop/orders", "/login", "/shop/orders", "/report", "/report", "/products", "/products" }
        )
            statuses.Add(
                (int)(
                    await new RunningAnswers(app)
                        .Answer(path)
                ).Status
            );

        Assert.Equal([200, 200, 429, 429, 200, 429, 200, 200], statuses);
    }

    [Fact]
    public async Task LimitsOneRouteByItsSmart()
    {
        var span = TimeSpan.FromMinutes(1);
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/report", () => "3 euros")
                        .Limited(1, span)
                )
            );
        await app.StartAsync();

        Assert.Equal(
            new Answer(HttpStatusCode.TooManyRequests, ""),
            await new RepeatingAnswers(2, new RunningAnswers(app))
                .Answer("/report")
        );
    }

    [Theory]
    [InlineData(1, 3, "200 429 429 429")]
    [InlineData(5, 3, "200 200 200 429")]
    [InlineData(5, 4, "200 200 200 200")]
    public async Task CountsForLimitOfAppToo(int routeLimit, int appLimit, string course)
    {
        var statuses = new List<string>();
        using var app =
            new TestedApp(
                new Routes(
                    new Limited(
                        routeLimit,
                        TimeSpan.FromMinutes(1),
                        new Get("/report", () => "3 euros")
                    ),
                    new Get("/products", () => "Teas")
                ),
                new RequestLimit(
                    appLimit,
                    TimeSpan.FromMinutes(1)
                )
            );
        await app.StartAsync();
        foreach (var path in new[] { "/report", "/report", "/report", "/products" })
        {
            var answer =
                await new RunningAnswers(app)
                    .Answer(path);
            statuses.Add($"{(int)answer.Status}");
        }

        Assert.Equal(
            course,
            string.Join(" ", statuses)
        );
    }

    [Fact]
    public async Task CountsForEachLimitAroundIt()
    {
        var statuses = new List<int>();
        using var app =
            new TestedApp(
                new Routes(
                    new Limited(
                        2,
                        TimeSpan.FromMinutes(1),
                        new Limited(
                            1,
                            TimeSpan.FromMinutes(1),
                            new Get("/report", () => "3 euros")
                        ),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await app.StartAsync();
        foreach (var path in new[] { "/report", "/report", "/orders" })
            statuses.Add(
                (int)(
                    await new RunningAnswers(app)
                        .Answer(path)
                ).Status
            );

        Assert.Equal([200, 429, 429], statuses);
    }

    [Theory]
    [InlineData("Limited > Closed > Get")]
    [InlineData("Closed > Limited > Get")]
    [InlineData("Closed > RouteGroup > Limited > Get")]
    [InlineData("Limited > RouteGroup > Closed > Get")]
    [InlineData("Closed > OpenForEveryone > Limited > Get")]
    [InlineData("Limited > Closed > OpenForAdmin > Get")]
    public async Task CountsUserAtEveryAddress(string nesting)
    {
        var path = nesting.Contains("RouteGroup") ? "/group" : "/";
        using var app =
            new VisitedApp(
                new Routes(
                    new NestedRoute(
                        nesting.Split(" > "),
                        1,
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea")))
                    )
                )
            );
        await app.StartAsync();
        await new CredentialsSendingAnswers("ada", "tea", new VisitorAnswers("203.0.113.7", app))
            .Answer(path);

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            (
                await new CredentialsSendingAnswers("ada", "tea", new VisitorAnswers("203.0.113.8", app))
                    .Answer(path)
            ).Status
        );
    }

    [Theory]
    [InlineData("around")]
    [InlineData("inside")]
    public async Task ChecksNoPasswordBeyondLimitOfAddress(string place)
    {
        var checkedPasswords = new ConcurrentQueue<string>();
        var span = TimeSpan.FromMinutes(1);
        var login = new AttemptNotingLogin(checkedPasswords);
        var orders = new Get("/orders", () => "Green tea");
        var statuses = new List<int>();
        using var app =
            new TestedApp(
                new Routes(
                    place == "around"
                        ? new Closed(login, orders)
                            .Limited(2, span)
                        : new Closed(
                            login,
                            orders.Limited(2, span)
                        )
                )
            );
        await app.StartAsync();
        foreach (var password in new[] { "milk", "milk", "tea" })
            statuses.Add(
                (int)(
                    await new RunningAnswers(app)
                        .Answer(
                            new HttpRequestMessage(HttpMethod.Get, "/orders") { Headers = { { "Password", password } } }
                        )
                ).Status
            );

        Assert.Equal(
            "401 401 429 after milk",
            $"{string.Join(" ", statuses)} after {string.Join(", ", checkedPasswords.Distinct())}"
        );
    }

    [Fact]
    public async Task TellsLongestWait()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Limited(
                        1,
                        TimeSpan.FromMinutes(1),
                        new GivenClock(),
                        new Limited(
                            1,
                            TimeSpan.FromMinutes(5),
                            new GivenClock(),
                            new Get("/report", () => "3 euros")
                        )
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var first = await client.GetAsync("/report");
        using var second = await client.GetAsync("/report");

        Assert.Equal(
            ["300"],
            second.Headers.GetValues("Retry-After")
        );
    }

    [Fact]
    public async Task LetsNamedWebsiteReadWhenToTryAgain()
    {
        using var app =
            new TestedApp(
                new AllowedOrigins("https://shop.example"),
                new RequestLimit(
                    10,
                    TimeSpan.FromMinutes(1)
                ),
                new Routes(
                    new Limited(
                        1,
                        TimeSpan.FromMinutes(1),
                        new Get("/report", () => "3 euros")
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("Origin", "https://shop.example");
        using var answer = await client.GetAsync("/report");

        Assert.Equal(
            ["Retry-After"],
            answer.Headers.GetValues("Access-Control-Expose-Headers")
        );
    }

    [Theory]
    [InlineData(0, 60)]
    [InlineData(10, 0)]
    public void RefusesUselessLimit(int requests, int seconds) =>
        Assert.StartsWith(
            $"The Limited allows {requests} requests in ",
            Assert.Throws<InvalidOperationException>(() =>
                new TestedApp(
                    new Routes(
                        new Limited(
                            requests,
                            TimeSpan.FromSeconds(seconds),
                            new Get("/report", () => "3 euros")
                        )
                    )
                ).Services
            ).Message
        );
}
