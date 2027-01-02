using System.Net;
using AspDeck.Access;
using AspDeck.Check;
using AspDeck.Ingredient;
using AspDeck.OpenApi;
using AspDeck.OpenId;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Feature;
using AspDeck.Tests.Host;
using AspDeck.Tests.Login;
using AspDeck.Tests.OpenId;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.OpenApi;

public sealed class OpenApiDescriptionTests
{
    [Theory]
    [InlineData("Development", HttpStatusCode.OK)]
    [InlineData("Production", HttpStatusCode.NotFound)]
    [InlineData("Staging", HttpStatusCode.NotFound)]
    public async Task IsThereInDevelopmentAlone(string environment, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
                        new OpenApiDescription(),
                        new Routes(new Get("/tea", () => "Green tea"))
                    )
                ).Answer("/openapi.json")
            ).Status
        );

    [Fact]
    public async Task IsOpenInAppWithFallbackPolicy() =>
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await new HostAnswers(
                    new TestedApp(
                        () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = "Development" }),
                        new OpenApiDescription(),
                        new Routes(new CookieRoute("Cookies")),
                        new AsIngredient(builder =>
                            builder.Services.AddAuthorization(options =>
                                options.FallbackPolicy =
                                    new AuthorizationPolicyBuilder()
                                        .RequireAuthenticatedUser()
                                        .Build()
                            )
                        )
                    )
                ).Answer("/openapi.json")
            ).Status
        );

    [Theory]
    [InlineData("", "/tea")]
    [InlineData("smart", "/tea /orders /articles")]
    [InlineData("constructor", "/tea /orders /articles")]
    public async Task HasClosedRoutesByOptionAlone(string option, string paths) =>
        Assert.Equal(
            paths,
            (
                await new PathListingAnswers(
                    new HostAnswers(
                        new TestedApp(
                            () => WebApplication.CreateBuilder(
                                new WebApplicationOptions { EnvironmentName = "Development" }
                            ),
                            option switch
                            {
                                "smart" =>
                                    new OpenApiDescription().WithClosed(),
                                "constructor" => new OpenApiDescription([], new ShownClosedRoutes()),
                                _ => new OpenApiDescription()
                            },
                            new Routes(
                                new Get("/tea", () => "Green tea"),
                                new Closed(
                                    new OpenIdLogin(new ShopSettings()),
                                    new Get("/orders", () => "Green tea"),
                                    new Open(new RoleAccess("editor"), new Get("/articles", () => "Green tea"))
                                )
                            )
                        )
                    )
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task KeepsFeatureBesideClosedRoutes() =>
        Assert.Equal(
            "\"Shop\"",
            (
                await new JsonPartAnswers(
                    new HostAnswers(
                        new TestedApp(
                            () => WebApplication.CreateBuilder(
                                new WebApplicationOptions { EnvironmentName = "Development" }
                            ),
                            new OpenApiDescription(new ShopTitleFeature())
                                .WithClosed(),
                            new Routes()
                        )
                    ),
                    "info",
                    "title"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task LeavesOtherDescriptionWithoutClosedRoutes() =>
        Assert.Equal(
            "/shop/tea",
            (
                await new PathListingAnswers(
                    new HostAnswers(
                        new TestedApp(
                            () => WebApplication.CreateBuilder(
                                new WebApplicationOptions { EnvironmentName = "Development" }
                            ),
                            new OpenApiDescription().WithClosed(),
                            new Routes(
                                new RouteGroup(
                                    "/shop",
                                    new OpenApiRoute(),
                                    new Get("/tea", () => "Green tea"),
                                    new Closed(new ShopTokenLogin(), new Get("/orders", () => "Green tea"))
                                )
                            )
                        )
                    )
                ).Answer("/shop/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("Development", "/tea")]
    [InlineData("Production", "")]
    public async Task ShowsClosedRoutesInDevelopmentAlone(string environment, string paths) =>
        Assert.Equal(
            paths,
            (
                await new PathListingAnswers(
                    new HostAnswers(
                        new TestedApp(
                            () => WebApplication.CreateBuilder(
                                new WebApplicationOptions { EnvironmentName = environment }
                            ),
                            new Routes(
                                new ClosedShowingRoute(new OpenApiRoute()),
                                new Closed(new ShopTokenLogin(), new Get("/tea", () => "Green tea"))
                            )
                        )
                    )
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task LeavesHealthAnswerOut() =>
        Assert.Equal(
            "/tea",
            (
                await new PathListingAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new Routes(
                                new OpenApiRoute(),
                                new Get("/health", new HealthAnswer()),
                                new Get("/tea", () => "Green tea")
                            )
                        )
                    )
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task WorksInAnyOrder()
    {
        var names = new List<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new OpenApiDescription(new ShopTitleFeature()),
                new Routes(new Get("/tea", () => "Green tea")),
                new JsonRules(new GivenJsonRules(options => options.WriteIndented = true)),
                new OnError(_ => Results.Text("Sorry"))
            )
        )
            names.Add(
                (
                    await new JsonPartAnswers(
                        new HostAnswers(
                            new TestedApp(
                                () => WebApplication.CreateBuilder(
                                    new WebApplicationOptions { EnvironmentName = "Development" }
                                ),
                                ingredients
                            )
                        ),
                        "info",
                        "title"
                    ).Answer("/openapi.json")
                ).Body
            );

        Assert.Equal(
            Enumerable.Repeat("\"Shop\"", 24),
            names
        );
    }

    [Theory]
    [InlineData("Development")]
    [InlineData("Production")]
    public async Task RefusesAppWithoutRoutes(string environment)
    {
        using var app =
            new TestedApp(
                () => WebApplication.CreateBuilder(new WebApplicationOptions { EnvironmentName = environment }),
                new OpenApiDescription()
            );

        Assert.Equal(
            "The app has an OpenApiDescription and no Routes. Add Routes to it.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
