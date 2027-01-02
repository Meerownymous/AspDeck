using System.Net;
using System.Text.RegularExpressions;
using AspDeck.Access;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.OpenId;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Tonga.IO;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class FallbackPageTests
{
    [Theory]
    [InlineData("/orders/7")]
    [InlineData("/orders/7/")]
    [InlineData("/orders/7?sort=price.up")]
    [InlineData("/users/a.b/orders")]
    public async Task AnswersUnknownPath(string path)
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "<h1>Tea</h1>"),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new StaticFiles("/", "wwwroot"),
                    new FallbackPage("/", "index.html"),
                    new Routes(new Get("/orders", () => "Green tea"))
                )
            ).Answer(path)
        );
    }

    [Fact]
    public async Task AnswersInAppWithoutRoutes()
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "<h1>Tea</h1>"),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new StaticFiles("/", "wwwroot"),
                    new FallbackPage("/", "index.html")
                )
            ).Answer("/orders/7")
        );
    }

    [Fact]
    public async Task AnswersWithoutLoginInEveryOrder()
    {
        const int PERMUTATIONS_OF_FIVE = 5 * 4 * 3 * 2;
        using var folder = new TempDirectory();
        var answers = new List<Answer>();
        foreach (var ingredients in
            new AllPermutations<IIngredient>(
                new StaticFiles("/", "wwwroot"),
                new FallbackPage("/", "index.html"),
                new Routes(
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))),
                        new Get("/orders", () => "Green tea")
                    )
                ),
                new AsIngredient(builder =>
                    builder.Services
                        .AddAuthorizationBuilder()
                        .SetFallbackPolicy(
                            new AuthorizationPolicyBuilder()
                                .RequireAuthenticatedUser()
                                .Build()
                        )
                ),
                new PlaceNotingIngredient(Place.BeforeLogin)
            )
        )
        {
            answers.Add(
                await new HostAnswers(
                    new FrontendApp(
                        folder,
                        [("wwwroot/index.html", "<h1>Tea</h1>")],
                        ingredients
                    )
                ).Answer("/orders/7")
            );
        }

        Assert.Equal(
            Enumerable.Repeat(new Answer(HttpStatusCode.OK, "<h1>Tea</h1>"), PERMUTATIONS_OF_FIVE),
            answers
        );
    }

    [Fact]
    public async Task AnswersLoggedInCaller()
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "<h1>Tea</h1>"),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new TestLogin("ada"),
                    new StaticFiles("/", "wwwroot"),
                    new FallbackPage("/", "index.html")
                )
            ).Answer("/orders/7")
        );
    }

    [Theory]
    [InlineData("/app.js")]
    [InlineData("/orders/app.js")]
    [InlineData("/orders.db")]
    [InlineData("/users/a.b")]
    [InlineData("/orders/7.")]
    [InlineData("/.git")]
    [InlineData("/.git/config")]
    [InlineData("/.well-known/change-password")]
    public async Task LeavesPathOfFileUnknown(string path)
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.NotFound, ""),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [
                        ("wwwroot/index.html", "<h1>Tea</h1>"),
                        ("wwwroot/orders.db", "secret")
                    ],
                    new StaticFiles("/", "wwwroot"),
                    new FallbackPage("/", "index.html")
                )
            ).Answer(path)
        );
    }

    [Theory]
    [InlineData("/products", HttpStatusCode.OK, "Green tea")]
    [InlineData("/orders", HttpStatusCode.Unauthorized, "")]
    [InlineData("/baskets", HttpStatusCode.MethodNotAllowed, "")]
    [InlineData("/api/ordres", HttpStatusCode.NotFound, "")]
    public async Task LetsRouteWin(string path, HttpStatusCode status, string body)
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(status, body),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new StaticFiles("/", "wwwroot"),
                    new FallbackPage("/", "index.html"),
                    new Routes(
                        new Get("/products", () => "Green tea"),
                        new Post("/baskets", () => "A basket"),
                        new Get("/api/{*path}", () => Results.NotFound()),
                        new Closed(
                            new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))),
                            new Get("/orders", () => "Two green teas")
                        )
                    )
                )
            ).Answer(path)
        );
    }

    [Fact]
    public async Task LeavesRouteClosedToOtherRoles()
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.Forbidden, ""),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new TestLogin("ada"),
                    new StaticFiles("/", "wwwroot"),
                    new FallbackPage("/", "index.html"),
                    new Routes(new Open(new RoleAccess("admin"), new Get("/settings", () => "dark")))
                )
            ).Answer("/settings")
        );
    }

    [Fact]
    public async Task LeavesPathOfProviderToLogin()
    {
        using var folder = new TempDirectory();
        using var provider = new ProviderApp("ada");
        await provider.StartAsync();

        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new StaticFiles("/", "wwwroot"),
                    new FallbackPage("/", "index.html"),
                    new Routes(new ProviderRoutes(new OpenIdLogin(new ShopSettings())))
                )
            ).Answer("/login/callback?error=access_denied")
        );
    }

    [Theory]
    [InlineData("POST")]
    [InlineData("PUT")]
    [InlineData("DELETE")]
    [InlineData("OPTIONS")]
    public async Task LeavesOtherMethodsUnknown(string method)
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.NotFound, ""),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new StaticFiles("/", "wwwroot"),
                    new FallbackPage("/", "index.html")
                )
            ).Answer(new HttpRequestMessage(new HttpMethod(method), "/orders/7"))
        );
    }

    [Fact]
    public async Task AnswersHeadWithLengthOfPage()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "<h1>Tea</h1>")],
                new StaticFiles("/", "wwwroot"),
                new FallbackPage("/", "index.html")
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.SendAsync(new HttpRequestMessage(HttpMethod.Head, "/orders/7"));

        Assert.Equal("<h1>Tea</h1>".Length, response.Content.Headers.ContentLength);
    }

    [Fact]
    public async Task PassesMiddlewareAtEachPlace()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "<h1>Tea</h1>")],
                new PlaceNotingIngredient(Place.BeforeFiles),
                new PlaceNotingIngredient(Place.BeforeLogin),
                new PlaceNotingIngredient(Place.BeforeRoute),
                new StaticFiles("/", "wwwroot"),
                new FallbackPage("/", "index.html")
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/orders/7");

        Assert.Equal(
            "BeforeFiles,BeforeLogin,BeforeRoute <h1>Tea</h1>",
            $"{response.Headers.NonValidated["Places"].ToString().Replace(", ", ",")} {await response.Content.ReadAsStringAsync()}"
        );
    }

    [Fact]
    public async Task ShowsAskedPathAfterAnswer()
    {
        using var folder = new TempDirectory();
        var paths = new List<string>();
        await new HostAnswers(
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "<h1>Tea</h1>")],
                new StaticFiles("/", "wwwroot"),
                new FallbackPage("/", "index.html"),
                new AsIngredient(
                    Place.BeforeFiles,
                    app => app.Use(async (HttpContext request, RequestDelegate next) =>
                        {
                            await next(request);
                            paths.Add($"{request.Request.Path} {request.Response.StatusCode}");
                        }
                    )
                )
            )
        ).Answer("/orders/7");

        Assert.Equal(["/orders/7 200"], paths);
    }

    [Fact]
    public async Task RefusesMissingStaticFiles()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "<h1>Tea</h1>")],
                new FallbackPage("/", "index.html")
            );

        Assert.Contains(
            "StaticFiles",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesMissingPage()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/app.js", "tea()")],
                new StaticFiles("/", "wwwroot"),
                new FallbackPage("/", "index.html")
            );

        Assert.Contains(
            "index.html",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("GET", "/api/ordres", "404 ")]
    [InlineData("GET", "/api", "404 ")]
    [InlineData("GET", "/API/ordres/7", "404 ")]
    [InlineData("HEAD", "/api/ordres", "404 ")]
    [InlineData("POST", "/api/ordres", "404 ")]
    [InlineData("GET", "/partners/ordres", "410 Gone")]
    [InlineData("DELETE", "/partners/ordres", "410 Gone")]
    [InlineData("OPTIONS", "/partners/ordres", "410 Gone")]
    [InlineData("GET", "/partners/app.js", "410 Gone")]
    [InlineData("GET", "/partners/.git", "410 Gone")]
    [InlineData("GET", "/partners/new/ordres", "200 New")]
    [InlineData("GET", "/partners/orders", "200 Green tea")]
    [InlineData("GET", "/partners/baskets", "405 ")]
    [InlineData("GET", "/apiary", "200 <h1>Tea</h1>")]
    [InlineData("GET", "/orders/api", "200 <h1>Tea</h1>")]
    public async Task ExceptsPaths(string method, string path, string answer)
    {
        using var folder = new TempDirectory();
        var given =
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new StaticFiles("/", "wwwroot"),
                    new FallbackPage("/", "index.html", new ExceptedPath("/api/"))
                        .Except(
                            "/partners",
                            Results.Text("Gone", statusCode: 410)
                        ).Except(
                            "/partners/new",
                            Results.Text("New")
                        ),
                    new Routes(
                        new RouteGroup("/partners",
                            new Get("/orders", () => "Green tea"),
                            new Post("/baskets", () => "A basket")
                        )
                    )
                )
            ).Answer(new HttpRequestMessage(new HttpMethod(method), path));

        Assert.Equal(answer, $"{(int)given.Status} {given.Body}");
    }

    [Fact]
    public async Task ExceptsPathBehindPathBase()
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.NotFound, ""),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new AsIngredient(Place.BeforeFiles, app => app.UsePathBase("/shop")),
                    new StaticFiles("/", "wwwroot"),
                    new FallbackPage("/", "index.html")
                        .Except("/api")
                )
            ).Answer("/shop/api/ordres")
        );
    }

    [Fact]
    public async Task ExceptsPathWithoutLogin()
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.NotFound, ""),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new AsIngredient(builder =>
                        builder.Services
                            .AddAuthorizationBuilder()
                            .SetFallbackPolicy(
                                new AuthorizationPolicyBuilder()
                                    .RequireAuthenticatedUser()
                                    .Build()
                            )
                    ),
                    new StaticFiles("/", "wwwroot"),
                    new FallbackPage("/", "index.html")
                        .Except("/api"),
                    new Routes(
                        new Closed(
                            new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))),
                            new Get("/orders", () => "Green tea")
                        )
                    )
                )
            ).Answer("/api/ordres")
        );
    }

    [Theory]
    [InlineData("api")]
    [InlineData("")]
    [InlineData("/api/{*path}")]
    public async Task RefusesUselessException(string path)
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "<h1>Tea</h1>")],
                new StaticFiles("/", "wwwroot"),
                new FallbackPage("/", "index.html")
                    .Except(path)
            );

        Assert.StartsWith(
            $"\"{path}\" is no path.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesSecondOneOnSamePath()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "<h1>Tea</h1>")],
                new StaticFiles("/", "wwwroot"),
                new FallbackPage("/", "index.html"),
                new FallbackPage("/", "index.html")
                    .Except("/api")
            );

        Assert.Contains(
            "FallbackPage, FallbackPage",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("/app", "200 <h1>App</h1>")]
    [InlineData("/app/orders/7", "200 <h1>App</h1>")]
    [InlineData("/APP/orders", "200 <h1>App</h1>")]
    [InlineData("/apple", "404 ")]
    [InlineData("/orders/7", "404 ")]
    [InlineData("/app/none.js", "404 ")]
    [InlineData("/app/api/ordres", "404 ")]
    public async Task AnswersBelowItsPath(string path, string answer)
    {
        using var folder = new TempDirectory();
        var given =
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("dist/app.html", "<h1>App</h1>")],
                    new StaticFiles("/assets", "dist"),
                    new FallbackPage("/app", "app.html")
                        .Except("/app/api")
                )
            ).Answer(path);

        Assert.Equal(answer, $"{(int)given.Status} {given.Body}");
    }

    [Theory]
    [InlineData("/orders/7", "200 Shop")]
    [InlineData("/admin/", "200 Admin")]
    [InlineData("/admin/users/7", "200 Admin")]
    [InlineData("/api/ordres", "404 ")]
    [InlineData("/admin/api/ordres", "404 ")]
    [InlineData("/admin/none.js", "404 ")]
    [InlineData("/wages", "401 ")]
    [InlineData("/admin/wages", "401 ")]
    public async Task LetsLongestPathAnswerInEveryOrder(string path, string answer)
    {
        const int PERMUTATIONS_OF_FIVE = 5 * 4 * 3 * 2;
        using var folder = new TempDirectory();
        var answers = new List<string>();
        foreach (var ingredients in
            new AllPermutations<IIngredient>(
                new StaticFiles("/", "wwwroot"),
                new StaticFiles("/admin", "dist"),
                new FallbackPage("/", "index.html")
                    .Except("/api"),
                new FallbackPage("/admin", "index.html")
                    .Except("/admin/api"),
                new Routes(
                    new Closed(
                        new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))),
                        new Get("/wages", () => "A lot"),
                        new Get("/admin/wages", () => "A lot")
                    )
                )
            )
        )
        {
            var given =
                await new HostAnswers(
                    new FrontendApp(
                        folder,
                        [("wwwroot/index.html", "Shop"), ("dist/index.html", "Admin")],
                        ingredients
                    )
                ).Answer(path);
            answers.Add($"{(int)given.Status} {given.Body}");
        }

        Assert.Equal(
            Enumerable.Repeat(answer, PERMUTATIONS_OF_FIVE),
            answers
        );
    }

    [Fact]
    public async Task RefusesPageMissingInNearestFolder()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "Shop"), ("dist/app.js", "admin()")],
                new StaticFiles("/", "wwwroot"),
                new StaticFiles("/admin", "dist"),
                new FallbackPage("/admin", "index.html")
            );

        Assert.Equal(
            "The app has a FallbackPage of /admin, and the folder of its StaticFiles has no index.html.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("/", "../secret.html", "has no ../secret.html")]
    [InlineData("/", "", "has the file")]
    [InlineData("/", "orders.db", "has the file orders.db")]
    [InlineData("app", "index.html", "\"app\" is no path.")]
    [InlineData("", "index.html", "\"\" is no path.")]
    public async Task RefusesUselessPage(string path, string file, string reason)
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [
                    ("secret.html", "secret"),
                    ("wwwroot/index.html", "<h1>Tea</h1>"),
                    ("wwwroot/orders.db", "secret")
                ],
                new StaticFiles("/", "wwwroot"),
                new FallbackPage(path, file)
            );

        Assert.Contains(
            reason,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesPageInSeveralFolders()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("shop/index.html", "Shop"), ("admin/index.html", "Admin")],
                new StaticFiles("/shop", "shop"),
                new StaticFiles("/admin", "admin"),
                new FallbackPage("/", "index.html")
            );

        Assert.Contains(
            "several StaticFiles have the file index.html: shop, admin.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesExceptionOutsideItsPath()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/app.html", "<h1>App</h1>")],
                new StaticFiles("/", "wwwroot"),
                new FallbackPage("/app", "app.html")
                    .Except("/api")
            );

        Assert.Contains(
            "excepts /api, which isn't below /app",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task LetsBrowserAskForPageAgain()
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "no-cache"),
            await new CacheTellingAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new StaticFiles("/", "wwwroot")
                        .Cached(
                            "/",
                            TimeSpan.FromDays(365)
                        ),
                    new FallbackPage("/", "index.html")
                )
            ).Answer("/orders/7")
        );
    }

    [Fact]
    public async Task AnswersUnchangedPageWith304()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "<h1>Tea</h1>")],
                new StaticFiles("/", "wwwroot"),
                new FallbackPage("/", "index.html")
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var first = await client.GetAsync("/orders/7");
        using var question = new HttpRequestMessage(HttpMethod.Get, "/orders/7");
        question.Headers.TryAddWithoutValidation("If-None-Match", $"{first.Headers.ETag}");
        using var second = await client.SendAsync(question);

        Assert.Equal("NotModified no-cache", $"{second.StatusCode} {second.Headers.CacheControl}");
    }

    [Fact]
    public async Task AnswersManyRequestsWithOneProblem()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "<h1>Tea</h1>")],
                new AsIngredient(builder =>
                    builder.Services.AddProblemDetails(options =>
                        options.CustomizeProblemDetails = problem =>
                            problem.ProblemDetails.Extensions[$"{problem.HttpContext.Request.Path}"] = "asked"
                    )
                ),
                new StaticFiles("/", "wwwroot"),
                new FallbackPage("/", "index.html")
                    .Except(
                        "/api",
                        Results.Problem(statusCode: 404, title: "No such address")
                    )
            );
        await app.StartAsync();
        await new RunningAnswers(app)
            .Answer("/api/first");

        Assert.Equal(
            """{"type":"https://tools.ietf.org/html/rfc9110#section-15.5.5","title":"No such address","status":404,"/api/second":"asked"}""",
            Regex.Replace(
                (
                    await new RunningAnswers(app)
                        .Answer("/api/second")
                ).Body,
                "\"traceId\":\"[^\"]*\",",
                ""
            )
        );
    }
}
