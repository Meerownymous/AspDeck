using System.Net;
using System.Text.Json;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Authorization;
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
}
