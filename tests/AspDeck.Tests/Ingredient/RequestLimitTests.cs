using System.Collections.Concurrent;
using System.Net;
using System.Security.Claims;
using AspDeck.Access;
using AspDeck.Feature;
using AspDeck.Check;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Feature;
using AspDeck.Tests.Host;
using AspDeck.Tests.Limit;
using AspDeck.Tests.Logger;
using AspDeck.Tests.Login;
using AspDeck.Tests.OpenId;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Tonga.IO;
using Tonga.Text;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class RequestLimitTests
{
    [Theory]
    [InlineData(2, HttpStatusCode.OK, "Green tea")]
    [InlineData(3, HttpStatusCode.TooManyRequests, "")]
    public async Task RefusesRequestBeyondLimit(int count, HttpStatusCode status, string body)
    {
        using var app =
            new VisitedApp(
                new RequestLimit(
                    2,
                    TimeSpan.FromMinutes(1)
                ),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();

        Assert.Equal(
            new Answer(status, body),
            await new RepeatingAnswers(count, new VisitorAnswers("203.0.113.7", app))
                .Answer("/orders")
        );
    }

    [Theory]
    [InlineData("203.0.113.7", "203.0.113.8", HttpStatusCode.OK)]
    [InlineData("203.0.113.7", "::ffff:203.0.113.7", HttpStatusCode.TooManyRequests)]
    [InlineData("::ffff:203.0.113.7", "::ffff:203.0.113.8", HttpStatusCode.OK)]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:2:ffff::9", HttpStatusCode.TooManyRequests)]
    [InlineData("2001:db8:1:2::1", "2001:db8:1:3::1", HttpStatusCode.OK)]
    [InlineData("", "", HttpStatusCode.TooManyRequests)]
    [InlineData("", "203.0.113.7", HttpStatusCode.OK)]
    public async Task CountsCallerWithoutLoginByAddress(string first, string second, HttpStatusCode status)
    {
        using var app =
            new VisitedApp(
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();
        await new VisitorAnswers(first, app)
            .Answer("/orders");

        Assert.Equal(
            status,
            (
                await new VisitorAnswers(second, app)
                    .Answer("/orders")
            ).Status
        );
    }

    [Fact]
    public async Task GivesEachUserAtOneAddressTheirOwnLimit()
    {
        using var app =
            new VisitedApp(
                new RequestLimit(
                    2,
                    TimeSpan.FromMinutes(1)
                ),
                new Routes(
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                        new Get("/ada", () => "Green tea")
                    ),
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "bob"), ("Secret", "tea"))),
                        new Get("/bob", () => "Black tea")
                    ),
                    new Get("/products", () => "Teas")
                )
            );
        await app.StartAsync();
        var visitor = new VisitorAnswers("203.0.113.7", app);
        var bodies = new List<string>();
        foreach (var _ in Enumerable.Range(0, 3))
        {
            var ada =
                await new CredentialsSendingAnswers("ada", "tea", visitor)
                    .Answer("/ada");
            var bob =
                await new CredentialsSendingAnswers("bob", "tea", visitor)
                    .Answer("/bob");
            var stranger = await visitor.Answer("/products");
            bodies.Add($"{ada.Body}, {bob.Body}, {stranger.Body}");
        }

        Assert.Equal(["Green tea, Black tea, Teas", "Green tea, Black tea, Teas", ", , "], bodies);
    }

    [Fact]
    public async Task CountsUserAtEveryAddressAndLogin()
    {
        using var app =
            new VisitedApp(
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new Routes(
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                        new Get("/orders", () => "Green tea")
                    ),
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                        new Get("/invoices", () => "3 euros")
                    )
                )
            );
        await app.StartAsync();
        await new CredentialsSendingAnswers("ada", "tea", new VisitorAnswers("203.0.113.7", app))
            .Answer("/orders");

        Assert.Equal(
            new Answer(HttpStatusCode.TooManyRequests, ""),
            await new CredentialsSendingAnswers("ada", "tea", new VisitorAnswers("203.0.113.8", app))
                .Answer("/invoices")
        );
    }

    [Theory]
    [InlineData("wrong")]
    [InlineData("crash")]
    public async Task ChecksNoPasswordBeyondLimitOfAddress(string wrongPassword)
    {
        var checkedPasswords = new ConcurrentQueue<string>();
        using var app =
            new VisitedApp(
                new RequestLimit(
                    2,
                    TimeSpan.FromMinutes(1)
                ),
                new Routes(
                    new Closed(
                        new AttemptNotingLogin(checkedPasswords),
                        new Get("/orders", () => "Green tea"),
                        new Open(
                            new EveryoneAccess(),
                            new Get("/help", () => "Ask Ada")
                        )
                    )
                )
            );
        await app.StartAsync();
        var answers = new List<Answer>();
        foreach (var (path, password) in
            new[] { ("/orders", wrongPassword), ("/help", wrongPassword), ("/orders", "tea"), ("/help", "tea") }
        )
            answers.Add(
                await new VisitorAnswers("203.0.113.7", app)
                    .Answer(new HttpRequestMessage(HttpMethod.Get, path) { Headers = { { "Password", password } } })
            );

        Assert.Equal(
            $"TooManyRequests, TooManyRequests after {wrongPassword}, {wrongPassword}",
            $"{answers[2].Status}, {answers[3].Status} after {new Joined(", ", checkedPasswords).Str()}"
        );
    }

    [Fact]
    public async Task KeepsLoginChecksOfAppIfNobodyBringsLogin()
    {
        using var app =
            new VisitedApp(
                new RequestLimit(
                    2,
                    TimeSpan.FromMinutes(1)
                ).UsersBypassAddressLimit(),
                new Routes(
                    new CookieRoute(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "ada")], "Cookies")),
                    new Get("/products", () => "Teas")
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var signedIn = await client.GetAsync("/cookie");
        await new RepeatingAnswers(20, new RunningAnswers(app))
            .Answer("/products");
        client.DefaultRequestHeaders.Add(
            "Cookie",
            signedIn.Headers.GetValues("Set-Cookie")
        );
        using var answer = await client.GetAsync("/products");

        Assert.Equal(HttpStatusCode.OK, answer.StatusCode);
    }

    [Fact]
    public async Task LetsUserPassFullAddressIfAsked()
    {
        var statuses = new List<int>();
        using var app =
            new VisitedApp(
                new RequestLimit(
                    2,
                    TimeSpan.FromMinutes(1)
                ).UsersBypassAddressLimit(),
                new Routes(
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                        new Get("/orders", () => "Green tea")
                    ),
                    new Get("/products", () => "Teas")
                )
            );
        await app.StartAsync();
        var visitor = new VisitorAnswers("203.0.113.7", app);
        await new RepeatingAnswers(20, visitor)
            .Answer("/products");
        foreach (var path in new[] { "/orders", "/products", "/orders", "/orders" })
            statuses.Add(
                (int)(
                    await new CredentialsSendingAnswers("ada", "tea", visitor)
                        .Answer(path)
                ).Status
            );

        Assert.Equal([200, 429, 200, 429], statuses);
    }

    [Theory]
    [InlineData("milk", 4)]
    [InlineData("crash", 4)]
    [InlineData("tea", 6)]
    public async Task ChecksNoEndlessPasswordsAtFullAddress(string password, int checkCount)
    {
        const int REQUESTS = 20;
        var checkedPasswords = new ConcurrentQueue<string>();
        using var app =
            new VisitedApp(
                new RequestLimit(
                    2,
                    TimeSpan.FromMinutes(1)
                ).UsersBypassAddressLimit(),
                new Routes(
                    new Closed(
                        new AttemptNotingLogin(checkedPasswords),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await app.StartAsync();
        var visitor = new VisitorAnswers("203.0.113.7", app);
        await new RepeatingAnswers(2, visitor)
            .Answer(new HttpRequestMessage(HttpMethod.Get, "/orders") { Headers = { { "Password", "milk" } } });
        await new RepeatingAnswers(REQUESTS, visitor)
            .Answer(new HttpRequestMessage(HttpMethod.Get, "/orders") { Headers = { { "Password", password } } });

        Assert.Equal(checkCount, checkedPasswords.Count);
    }

    [Theory]
    [InlineData(false, 2)]
    [InlineData(true, 4)]
    public async Task ChecksNoBurstOfPasswordsBeyondLimit(bool bypasses, int checkCount)
    {
        const int BURST = 40;
        var checkedPasswords = new ConcurrentQueue<string>();
        var limit =
            new RequestLimit(
                2,
                TimeSpan.FromMinutes(1)
            );
        using var app =
            new VisitedApp(
                bypasses ? limit.UsersBypassAddressLimit() : limit,
                new Routes(
                    new Closed(
                        new AttemptNotingLogin(checkedPasswords),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await app.StartAsync();
        var visitor = new VisitorAnswers("203.0.113.7", app);
        await Task.WhenAll(
            Enumerable.Range(0, BURST)
                .Select(_ =>
                    visitor.Answer(
                        new HttpRequestMessage(HttpMethod.Get, "/orders") { Headers = { { "Password", "slow milk" } } }
                    )
                )
        );

        Assert.Equal(checkCount, checkedPasswords.Count);
    }

    [Fact]
    public async Task LetsBurstOfUsersPassAtOneAddress()
    {
        const int USERS = 10;
        using var app =
            new VisitedApp(
                new RequestLimit(
                    2,
                    TimeSpan.FromMinutes(1)
                ),
                new Routes(
                    new Closed(
                        new AttemptNotingLogin(new ConcurrentQueue<string>()),
                        new Limited(
                            1,
                            TimeSpan.FromMinutes(1),
                            new Get("/orders", () => "Green tea")
                        )
                    )
                )
            );
        await app.StartAsync();
        var visitor = new VisitorAnswers("203.0.113.7", app);

        Assert.All(
            await Task.WhenAll(
                Enumerable.Range(0, USERS)
                    .Select(number =>
                        visitor.Answer(
                            new HttpRequestMessage(HttpMethod.Get, "/orders")
                            {
                                Headers = { { "Password", $"slow tea {number}" } }
                            }
                        )
                    )
            ),
            answer => Assert.Equal(HttpStatusCode.OK, (HttpStatusCode)answer.Status)
        );
    }

    [Fact]
    public async Task CountsUserInEveryNestingOfRoutes()
    {
        const int DEPTH = 2;
        var statuses = new HashSet<HttpStatusCode>();
        var nestings =
            new ClosedNestings(DEPTH)
                .Where(blocks => blocks.Contains("Unlimited") is false)
                .ToArray();
        var login = new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea")));
        using var app =
            new VisitedApp(
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new AsIngredient(builder =>
                    builder.Services.AddAuthorization(options =>
                        options.AddPolicy("any", policy => policy.RequireAssertion(_ => true))
                    )
                ),
                new Routes(
                    new CookieRoute("Cookies"),
                    new JoinedRoute(
                        nestings
                            .Select(IRoute (blocks, index) =>
                                new RouteGroup($"/{index}", new NestedRoute(blocks, login))
                            ).ToArray()
                    )
                )
            );
        await app.StartAsync();
        foreach (
            var (index, blocks) in
            nestings
                .Index()
                .Prepend((0, nestings[0]))
        )
        {
            var groups = blocks.Where(block => block == "RouteGroup");
            statuses.Add(
                (
                    await new CredentialsSendingAnswers(
                        "ada",
                        "tea",
                        new VisitorAnswers($"10.0.{index / 250}.{index % 250}", app)
                    ).Answer($"/{index}{string.Concat(groups.Select(_ => "/group"))}")
                ).Status
            );
        }

        Assert.Equal([HttpStatusCode.OK, HttpStatusCode.TooManyRequests], statuses);
    }

    [Theory]
    [InlineData("ada", HttpStatusCode.TooManyRequests)]
    [InlineData("", HttpStatusCode.OK)]
    public async Task CountsUserOfLoginForWholeApp(string userKey, HttpStatusCode status)
    {
        using var app =
            new VisitedApp(
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new TestLogin(userKey),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();
        await new VisitorAnswers("203.0.113.7", app)
            .Answer("/orders");

        Assert.Equal(
            status,
            (
                await new VisitorAnswers("203.0.113.8", app)
                    .Answer("/orders")
            ).Status
        );
    }

    [Fact]
    public async Task CountsUserTheRouteTakesAmongSeveral()
    {
        using var app =
            new VisitedApp(
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new TestLogin("bob"),
                new Routes(
                    new Closed(new AttemptNotingLogin([])),
                    new Get(
                        "/name",
                        [Authorize(AuthenticationSchemes = "TestLogin,AttemptNotingLogin")] (User user) => $"\"{user.Name}\""
                    ),
                    new Get("/bob", (HttpContext request) => $"{request.User.Identity?.Name}")
                )
            );
        await app.StartAsync();
        var answers = new List<Answer>();
        foreach (var path in new[] { "/name", "/bob" })
            answers.Add(
                await new RunningAnswers(app)
                    .Answer(new HttpRequestMessage(HttpMethod.Get, path) { Headers = { { "Password", "tea" } } })
            );

        Assert.Equal(
            [new Answer(HttpStatusCode.OK, "\"\""), new Answer(HttpStatusCode.OK, "bob")],
            answers
        );
    }

    [Fact]
    public async Task AsksNoRoleOfRefusedUserBeyondLimit()
    {
        var askedUsers = new ConcurrentQueue<string>();
        using var app =
            new VisitedApp(
                new RequestLimit(
                    2,
                    TimeSpan.FromMinutes(1)
                ),
                new Roles(user =>
                {
                    askedUsers.Enqueue(user.Name);
                    return ["guest"];
                }),
                new Routes(
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                        new Open(
                            new RoleAccess("admin"),
                            new Get("/settings", () => "dark")
                        )
                    )
                )
            );
        await app.StartAsync();
        await new CredentialsSendingAnswers(
            "ada",
            "tea",
            new RepeatingAnswers(5, new VisitorAnswers("203.0.113.7", app))
        ).Answer("/settings");

        Assert.Equal(["ada", "ada"], askedUsers);
    }

    [Theory]
    [InlineData("GET", "/app.js", HttpStatusCode.OK)]
    [InlineData("GET", "/health", HttpStatusCode.OK)]
    [InlineData("OPTIONS", "/orders", HttpStatusCode.NoContent)]
    [InlineData("GET", "/orders", HttpStatusCode.TooManyRequests)]
    [InlineData("GET", "/page/of/frontend", HttpStatusCode.TooManyRequests)]
    [InlineData("GET", "/unknown.js", HttpStatusCode.TooManyRequests)]
    [InlineData("POST", "/orders", HttpStatusCode.TooManyRequests)]
    [InlineData("GET", "/cookie", HttpStatusCode.TooManyRequests)]
    public async Task CountsWhatNoEarlierPlaceAnswers(string method, string path, HttpStatusCode status)
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "<h1>Tea</h1>"), ("wwwroot/app.js", "tea()")],
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new StaticFiles(),
                new FallbackPage(),
                new AllowedOrigins("https://shop.example"),
                new Routes(
                    new Get("/health", new HealthAnswer())
                        .Unlimited(),
                    new Closed(
                        new RoleGivingCookieLogin(),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            status,
            (
                await new RepeatingAnswers(3, new RunningAnswers(app))
                    .Answer(
                        new HttpRequestMessage(new HttpMethod(method), path)
                        {
                            Headers = { { "Origin", "https://shop.example" }, { "Access-Control-Request-Method", "GET" } }
                        }
                    )
            ).Status
        );
    }

    [Theory]
    [InlineData("/login")]
    [InlineData("/login/callback")]
    public async Task CountsLoginAtProvider(string path)
    {
        using var provider = new ProviderApp("ada");
        using var app =
            new ProviderAskingApp(
                provider,
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new Routes(new Closed(new OpenIdLogin(new ShopSettings())))
            );
        await provider.StartAsync();
        await app.StartAsync();

        Assert.Equal(
            HttpStatusCode.TooManyRequests,
            (
                await new RepeatingAnswers(2, new RunningAnswers(app))
                    .Answer(path)
            ).Status
        );
    }

    [Fact]
    public async Task LimitsAlikeInEveryOrder()
    {
        const int PERMUTATIONS_OF_FOUR = 4 * 3 * 2;
        var courses = new List<string>();
        using var folder = new TempDirectory();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new RequestLimit(
                    2,
                    TimeSpan.FromMinutes(1)
                ),
                new Routes(
                    new Get("/health", new HealthAnswer())
                        .Unlimited(),
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                        new Get("/orders", () => "Green tea")
                    )
                ),
                new StaticFiles(),
                new OnError(_ => Results.Text("Sorry"))
            )
        )
        {
            using var app = new FrontendApp(folder, [("wwwroot/app.js", "tea()")], ingredients);
            await app.StartAsync();
            var statuses = new List<int>();
            foreach (
                var (path, secret) in
                new[]
                {
                    ("/orders", "tea"), ("/orders", "tea"), ("/orders", "tea"), ("/orders", "milk"), ("/orders", "milk"),
                    ("/orders", "milk"), ("/app.js", "milk"), ("/health", "milk")
                }
            )
                statuses.Add(
                    (int)(
                        await new CredentialsSendingAnswers("ada", secret, new RunningAnswers(app))
                            .Answer(path)
                    ).Status
                );
            courses.Add(
                new Joined(
                    " ",
                    statuses.Select(status => $"{status}")
                ).Str()
            );
        }

        Assert.Equal(
            Enumerable.Repeat("200 200 429 401 401 429 200 200", PERMUTATIONS_OF_FOUR),
            courses
        );
    }

    [Theory]
    [InlineData(0, "60")]
    [InlineData(45.5, "15")]
    [InlineData(59.9, "1")]
    public async Task TellsSecondsUntilNextSpan(double waitedSeconds, string seconds)
    {
        var time = TimeSpan.Zero;
        using var app =
            new TestedApp(
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1),
                    new GivenClock(() => time)
                ),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var first = await client.GetAsync("/orders");
        time = TimeSpan.FromSeconds(waitedSeconds);
        using var second = await client.GetAsync("/orders");

        Assert.Equal(
            [seconds],
            second.Headers.GetValues("Retry-After")
        );
    }

    [Fact]
    public async Task AnswersAgainInNextSpan()
    {
        var time = TimeSpan.Zero;
        using var app =
            new TestedApp(
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1),
                    new GivenClock(() => time)
                ),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();
        await new RepeatingAnswers(2, new RunningAnswers(app))
            .Answer("/orders");
        time = TimeSpan.FromMinutes(1);

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new RunningAnswers(app)
                .Answer("/orders")
        );
    }

    [Theory]
    [InlineData("203.0.113.8", HttpStatusCode.OK)]
    [InlineData("203.0.113.7", HttpStatusCode.TooManyRequests)]
    public async Task CountsVisitorBehindNamedProxy(string forwardedFor, HttpStatusCode status)
    {
        using var app =
            new VisitedApp(
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new ReverseProxy("10.0.0.4"),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();
        var proxy = new VisitorAnswers("10.0.0.4", app);
        await proxy.Answer(
            new HttpRequestMessage(HttpMethod.Get, "/orders") { Headers = { { "X-Forwarded-For", "203.0.113.7" } } }
        );

        Assert.Equal(
            status,
            (
                await proxy.Answer(
                    new HttpRequestMessage(HttpMethod.Get, "/orders") { Headers = { { "X-Forwarded-For", forwardedFor } } }
                )
            ).Status
        );
    }

    [Theory]
    [InlineData(1, "Location,Retry-After")]
    [InlineData(2, "Location,Retry-After")]
    public async Task LetsNamedWebsiteReadWhenToTryAgain(int count, string readableHeaders)
    {
        using var app =
            new TestedApp(
                new AllowedOrigins(["https://shop.example"], new LocationExposingFeature()),
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1)
                ),
                new Routes(new Get("/orders", () => "Green tea"))
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        client.DefaultRequestHeaders.Add("Origin", "https://shop.example");
        var headers = new List<string>();
        foreach (var _ in Enumerable.Range(0, count))
        {
            using var answer = await client.GetAsync("/orders");
            headers.Add(
                new Joined(
                    ",",
                    answer.Headers
                        .GetValues("Access-Control-Expose-Headers")
                        .SelectMany(value => value.Split(','))
                        .Order()
                ).Str()
            );
        }

        Assert.Equal(readableHeaders, headers[^1]);
    }

    [Fact]
    public async Task LogsFirstRefusalOfSpanAlone()
    {
        var messages = new ConcurrentQueue<string>();
        using var app =
            new VisitedApp(
                new RequestLimit(
                    1,
                    TimeSpan.FromMinutes(1),
                    new GivenClock()
                ),
                new Routes(new Get("/orders", () => "Green tea")),
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new MessageNotingLogger(messages))
                    )
                )
            );
        await app.StartAsync();
        await new RepeatingAnswers(4, new VisitorAnswers("203.0.113.7", app))
            .Answer("/orders");

        Assert.Equal(
            ["Information: The address 203.0.113.7 has used up its limit and gets 429 for the next 60 seconds. "],
            messages.Where(message => message.Contains("429 for"))
        );
    }

    [Theory]
    [InlineData(0, 60)]
    [InlineData(-1, 60)]
    [InlineData(10, 0)]
    [InlineData(10, -1)]
    public void RefusesUselessLimit(int requests, int seconds) =>
        Assert.StartsWith(
            $"The RequestLimit allows {requests} requests in ",
            Assert.Throws<InvalidOperationException>(() =>
                new TestedApp(
                    new RequestLimit(
                        requests,
                        TimeSpan.FromSeconds(seconds)
                    )
                ).Services
            ).Message
        );

    [Fact]
    public void RefusesSecondOne() =>
        Assert.StartsWith(
            "An app can have one ingredient for the limit of requests",
            Assert.Throws<InvalidOperationException>(() =>
                new TestedApp(
                    new RequestLimit(10, TimeSpan.MaxValue),
                    new RequestLimit(20, TimeSpan.MaxValue)
                ).Services
            ).Message
        );
}
