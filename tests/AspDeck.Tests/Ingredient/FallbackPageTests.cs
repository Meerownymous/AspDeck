using System.Net;
using AspDeck.Access;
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
                    new StaticFiles(),
                    new FallbackPage(),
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
                    new StaticFiles(),
                    new FallbackPage()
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
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new StaticFiles(),
                new FallbackPage(),
                new Routes(
                    new Closed(
                        new BasicAuthLogin(
                            new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                        ),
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
                    new StaticFiles(),
                    new FallbackPage()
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
                    new StaticFiles(),
                    new FallbackPage()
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
                    new StaticFiles(),
                    new FallbackPage(),
                    new Routes(
                        new Get("/products", () => "Green tea"),
                        new Post("/baskets", () => "A basket"),
                        new Get("/api/{*path}", () => Results.NotFound()),
                        new Closed(
                            new BasicAuthLogin(
                                new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                            ),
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
                    new StaticFiles(),
                    new FallbackPage(),
                    new Routes(
                        new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                    )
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
                    new StaticFiles(),
                    new FallbackPage(),
                    new Routes(
                        new Closed(new OpenIdLogin(new ShopSettings()))
                    )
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
                    new StaticFiles(),
                    new FallbackPage()
                )
            ).Answer(
                new HttpRequestMessage(new HttpMethod(method), "/orders/7")
            )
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
                new StaticFiles(),
                new FallbackPage()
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
                new StaticFiles(),
                new FallbackPage()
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
                new StaticFiles(),
                new FallbackPage(),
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
                new FallbackPage()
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
                new StaticFiles(),
                new FallbackPage()
            );

        Assert.Contains(
            "index.html",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
