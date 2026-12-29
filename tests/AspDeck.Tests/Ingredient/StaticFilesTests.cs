using System.Net;
using System.Text.Json;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Feature;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Tonga.IO;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class StaticFilesTests
{
    [Fact]
    public async Task AnswersRootWithIndexPage()
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "<h1>Tea</h1>"),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new StaticFiles()
                )
            ).Answer("/")
        );
    }

    [Fact]
    public async Task LoadsWithoutLoginInEveryOrder()
    {
        const int PERMUTATIONS_OF_FOUR = 4 * 3 * 2;
        using var folder = new TempDirectory();
        var answers = new List<Answer>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new StaticFiles(),
                new Routes(
                    new Closed(
                        new BasicAuthLogin(
                            new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                        ),
                        new Get("/{*page}", () => "Closed")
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
                new PlaceNotingIngredient(Place.BeforeFiles)
            )
        )
        {
            answers.Add(
                await new HostAnswers(
                    new FrontendApp(
                        folder,
                        [("wwwroot/login.js", "login()")],
                        ingredients
                    )
                ).Answer("/login.js")
            );
        }

        Assert.Equal(
            Enumerable.Repeat(new Answer(HttpStatusCode.OK, "login()"), PERMUTATIONS_OF_FOUR),
            answers
        );
    }

    [Fact]
    public async Task OpensWellKnownFolder()
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Contact: ada@shop.example"),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/.well-known/security.txt", "Contact: ada@shop.example")],
                    new StaticFiles()
                )
            ).Answer("/.well-known/security.txt")
        );
    }

    [Theory]
    [InlineData("/../secret.txt")]
    [InlineData("/..%2fsecret.txt")]
    [InlineData("/..\\secret.txt")]
    [InlineData("//secret.txt")]
    [InlineData("/.env")]
    [InlineData("/.git/config.txt")]
    [InlineData("/.well-known/.env.txt")]
    [InlineData("/orders.db")]
    [InlineData("/pictures/")]
    public async Task KeepsOtherFilesBack(string path)
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [
                    ("secret.txt", "secret"),
                    ("wwwroot/.env", "secret"),
                    ("wwwroot/.git/config.txt", "secret"),
                    ("wwwroot/.well-known/.env.txt", "secret"),
                    ("wwwroot/orders.db", "secret"),
                    ("wwwroot/pictures/tea.txt", "tea")
                ],
                new StaticFiles()
            );
        await app.StartAsync();

        Assert.Equal(
            404,
            (
                await app.GetTestServer()
                    .SendAsync(request =>
                    {
                        request.Request.Method = "GET";
                        request.Request.Path = path;
                    })
            ).Response.StatusCode
        );
    }

    [Fact]
    public async Task FindsFolderBesideProgram()
    {
        using var elsewhere = new TempDirectory();
        using var folder = new TempDirectory($"{AppContext.BaseDirectory}/wwwroot");
        await File.WriteAllTextAsync($"{folder.Value().FullName}/index.html", "Published");

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Published"),
            await new HostAnswers(new FrontendApp(elsewhere, [], new StaticFiles()))
                .Answer("/")
        );
    }

    [Fact]
    public async Task FindsFolderOfProject()
    {
        using var elsewhere = new TempDirectory();
        using var project = new TempDirectory();
        await File.WriteAllTextAsync($"{project.Value().FullName}/index.html", "In work");
        var manifest =
            JsonSerializer.Serialize(
                new
                {
                    ContentRoots = new[] { $"{project.Value().FullName}/" },
                    Root = new { Patterns = new[] { new { ContentRootIndex = 0, Pattern = "**", Depth = 0 } } }
                }
            );

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "In work"),
            await new HostAnswers(
                new FrontendApp(
                    elsewhere,
                    [("shop.staticwebassets.runtime.json", manifest)],
                    new AsIngredient(builder =>
                        builder.Configuration[WebHostDefaults.StaticWebAssetsKey] =
                            $"{elsewhere.Value().FullName}/shop.staticwebassets.runtime.json"
                    ),
                    new StaticFiles()
                )
            ).Answer("/")
        );
    }

    [Fact]
    public async Task RefusesMissingFolder()
    {
        using var folder = new TempDirectory();
        using var app = new FrontendApp(folder, [], new StaticFiles());

        Assert.Contains(
            "wwwroot",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("/", "no-cache")]
    [InlineData("/app.js", "no-cache")]
    [InlineData("/assets/tea.js", "max-age=31536000")]
    [InlineData("/assets/icons/", "max-age=31536000")]
    [InlineData("/assets/live/news.js", "max-age=60")]
    [InlineData("/assetsold/tea.js", "no-cache")]
    [InlineData("/fonts/tea.txt", "max-age=3600")]
    public async Task TellsBrowserHowLongToKeepFile(string path, string rule)
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, rule),
            await new CacheTellingAnswers(
                new FrontendApp(
                    folder,
                    [
                        ("wwwroot/index.html", "<h1>Tea</h1>"),
                        ("wwwroot/app.js", "tea()"),
                        ("wwwroot/assets/tea.js", "tea()"),
                        ("wwwroot/assets/icons/index.html", "<h1>Icons</h1>"),
                        ("wwwroot/assets/live/news.js", "news()"),
                        ("wwwroot/assetsold/tea.js", "tea()"),
                        ("wwwroot/fonts/tea.txt", "tea")
                    ],
                    new StaticFiles(
                        new CachedFiles(
                            "/assets",
                            TimeSpan.FromDays(365)
                        ),
                        new CachedFiles(
                            "/fonts/",
                            TimeSpan.FromHours(1)
                        )
                    ).Cached(
                        "/assets/live",
                        TimeSpan.FromMinutes(1)
                    )
                )
            ).Answer(path)
        );
    }

    [Fact]
    public async Task KeepsEveryFileBelowRoot()
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "max-age=60"),
            await new CacheTellingAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/index.html", "<h1>Tea</h1>")],
                    new StaticFiles()
                        .Cached(
                            "/",
                            TimeSpan.FromMinutes(1)
                        )
                )
            ).Answer("/")
        );
    }

    [Fact]
    public async Task CountsPathBehindPathBase()
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "max-age=60"),
            await new CacheTellingAnswers(
                new FrontendApp(
                    folder,
                    [("wwwroot/assets/tea.js", "tea()")],
                    new AsIngredient(Place.BeforeFiles, app => app.UsePathBase("/shop")),
                    new StaticFiles()
                        .Cached(
                            "/assets",
                            TimeSpan.FromMinutes(1)
                        )
                )
            ).Answer("/shop/assets/tea.js")
        );
    }

    [Theory]
    [InlineData("GET")]
    [InlineData("HEAD")]
    public async Task AnswersUnchangedFileWith304(string method)
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "<h1>Tea</h1>")],
                new StaticFiles()
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var first = await client.GetAsync("/");
        using var question = new HttpRequestMessage(new HttpMethod(method), "/");
        question.Headers.TryAddWithoutValidation("If-None-Match", $"{first.Headers.ETag}");
        using var second = await client.SendAsync(question);

        Assert.Equal("NotModified no-cache", $"{second.StatusCode} {second.Headers.CacheControl}");
    }

    [Theory]
    [InlineData("assets", 60)]
    [InlineData("", 60)]
    [InlineData("/assets/*", 60)]
    [InlineData("/assets", -1)]
    public async Task RefusesUselessCache(string path, int seconds)
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "<h1>Tea</h1>")],
                new StaticFiles()
                    .Cached(
                        path,
                        TimeSpan.FromSeconds(seconds)
                    )
            );

        Assert.Contains(
            path,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesSecondOne()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/index.html", "<h1>Tea</h1>")],
                new StaticFiles(),
                new StaticFiles()
                    .Cached(
                        "/assets",
                        TimeSpan.FromDays(365)
                    )
            );

        Assert.Contains(
            "StaticFiles, StaticFiles",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("/about.html", "wwwroot/about.html", "GET /about.html")]
    [InlineData("/about.html/", "wwwroot/about.html", "GET /about.html")]
    [InlineData("/", "wwwroot/index.html", "GET /")]
    [InlineData("/teas", "wwwroot/teas/index.html", "GET /teas")]
    [InlineData("/teas/", "wwwroot/teas/index.html", "GET /teas")]
    [InlineData("/my files/tea.txt", "wwwroot/my files/tea.txt", "GET /my files/tea.txt")]
    public async Task RefusesFileOnPathOfRoute(string pattern, string file, string route)
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [(file, "<h1>Tea</h1>")],
                new Routes(new Get(pattern, () => "Green tea")),
                new StaticFiles()
            );

        Assert.StartsWith(
            $"The file {file} answers {route} ahead of the route {route}.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesFileOnPathOfGroup()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/teas/green/index.html", "<h1>Tea</h1>")],
                new StaticFiles(),
                new Routes(
                    new RouteGroup(
                        "/teas",
                        new RouteGroup("/green", new Get("/", () => "Green tea"))
                    )
                )
            );

        Assert.Contains(
            "wwwroot/teas/green/index.html answers GET /teas/green",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesFileOnPathAddedWithoutRoutes()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/about.html", "<h1>Tea</h1>")],
                new StaticFiles(),
                new AsIngredient(Place.Routes, webApp => webApp.Map("/about.html", () => "Green tea"))
            );

        Assert.Contains(
            "wwwroot/about.html",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesFileBelowRequestPath()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/about.html", "<h1>Tea</h1>")],
                new StaticFiles(new FilesBelowPath("/static")),
                new Routes(
                    new Get("/about.html", () => "Green tea"),
                    new Get("/static/about.html", () => "Green tea")
                )
            );

        Assert.Contains(
            "answers GET /static/about.html",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task LeavesSpellingToFileSystem()
    {
        using var folder = new TempDirectory();
        using var app =
            new FrontendApp(
                folder,
                [("wwwroot/about.html", "<h1>Tea</h1>")],
                new StaticFiles(),
                new Routes(new Get("/About.html", () => "Green tea"))
            );
        var failure = await Record.ExceptionAsync(() => app.StartAsync());

        Assert.Equal(
            File.Exists($"{folder.Value().FullName}/wwwroot/About.html"),
            failure is InvalidOperationException
        );
    }

    [Theory]
    [InlineData("GET", "/teas/{name}", "/teas/green.txt", "file")]
    [InlineData("GET", "/orders.db", "/orders.db", "route")]
    [InlineData("GET", "/.env", "/.env", "route")]
    [InlineData("GET", "/teas", "/teas", "route")]
    [InlineData("POST", "/teas/green.txt", "/teas/green.txt", "file")]
    [InlineData("DELETE", "/teas/green.txt", "/teas/green.txt", "file")]
    public async Task StartsBesideOtherRoutes(string method, string pattern, string path, string body)
    {
        using var folder = new TempDirectory();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, body),
            await new HostAnswers(
                new FrontendApp(
                    folder,
                    [
                        ("wwwroot/teas/green.txt", "file"),
                        ("wwwroot/orders.db", "file"),
                        ("wwwroot/.env", "file")
                    ],
                    new StaticFiles(),
                    new Routes(new HttpMethodRoute(method, pattern, () => "route"))
                )
            ).Answer(path)
        );
    }
}
