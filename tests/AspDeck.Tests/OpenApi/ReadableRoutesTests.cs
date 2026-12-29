using System.Collections.Concurrent;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.OpenApi;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Access;
using AspDeck.Tests.Host;
using AspDeck.Tests.Logger;
using AspDeck.Tests.Login;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Xunit;

namespace AspDeck.Tests.OpenApi;

public sealed class ReadableRoutesTests
{
    [Theory]
    [InlineData("/openapi.json", "/tea /a/tea /a/b/tea /c/tea /a/late")]
    [InlineData("/a/openapi.json", "/a/tea /a/b/tea")]
    [InlineData("/a/b/openapi.json", "/a/b/tea")]
    [InlineData("/c/openapi.json", "/c/tea")]
    public async Task AreThoseOfTheirGroup(string description, string paths) =>
        Assert.Equal(
            paths,
            (
                await new PathListingAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new Routes(
                                new OpenApiRoute(),
                                new Get("/tea", () => "Green tea"),
                                new RouteGroup(
                                    "/a",
                                    new OpenApiRoute(),
                                    new Get("/tea", () => "Green tea"),
                                    new RouteGroup("/b", new OpenApiRoute(), new Get("/tea", () => "Green tea"))
                                ),
                                new RouteGroup("/c", new Get("/tea", () => "Green tea"), new OpenApiRoute()),
                                new RouteGroup("/a", new Get("/late", () => "Green tea"))
                            )
                        )
                    )
                ).Answer(description)
            ).Body
        );

    [Theory]
    [InlineData("/one/openapi.json", "/one/tea")]
    [InlineData("/two/openapi.json", "/two/tea")]
    public async Task AreThoseOfEachGroupWithSameDescription(string description, string paths)
    {
        var shared = new OpenApiRoute();

        Assert.Equal(
            paths,
            (
                await new PathListingAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new Routes(
                                new RouteGroup("/one", shared, new Get("/tea", () => "Green tea")),
                                new RouteGroup("/two", shared, new Get("/tea", () => "Green tea"))
                            )
                        )
                    )
                ).Answer(description)
            ).Body
        );
    }

    [Theory]
    [InlineData("/openapi.json", "/box/outer /help /plain /plans /tea")]
    [InlineData("/guests/openapi.json", "/box/outer /help /plain /plans /tea")]
    [InlineData("/shop/openapi.json", "/box/outer /help /orders /plain /plans /tea")]
    [InlineData("/editors/openapi.json", "/articles /box/outer /help /orders /plain /plans /tea")]
    [InlineData("/staff/openapi.json", "/box/outer /help /plain /plans /staff/wages /tea")]
    [InlineData("/box/openapi.json", "/box/inner /box/outer")]
    public async Task AreThoseTheirReadersMayCall(string description, string paths) =>
        Assert.Equal(
            paths,
            string.Join(
                " ",
                (
                    await new PathListingAnswers(
                        new HostAnswers(new SeveralReadersApp())
                    ).Answer(description)
                ).Body
                    .Split(' ')
                    .Order(StringComparer.Ordinal)
            )
        );

    [Theory]
    [InlineData(1, "ada", "bob")]
    [InlineData(2, "ada")]
    public async Task LeaveOutEachRouteTheirReaderMayNotCall(int depth, params string[] clients)
    {
        string[][] nestings =
        [
            .. new ClosedNestings(depth),
            .. new ClosedNestings(depth)
                .Where(blocks => blocks[^1] == "Get")
                .Select(blocks => (string[])[.. blocks[..^1], "Get, OpenApiRoute"])
        ];
        using var app =
            new TestedApp(
                new Routes(
                    [
                        new CookieRoute("Cookies"),
                        new OpenApiRoute(),
                        .. clients.Select(client =>
                            new ClientNestingsRoute(client, nestings)
                        )
                    ]
                ),
                new AsIngredient(builder =>
                    builder.Services
                        .AddHttpContextAccessor()
                        .AddSingleton<IClaimsTransformation>(services =>
                            new RoleHeaderTransformation(services.GetRequiredService<IHttpContextAccessor>())
                        ).AddAuthorization(options =>
                            options.AddPolicy("any", policy => policy.RequireAssertion(_ => true))
                        )
                ),
                new AsIngredient(builder => builder.Logging.SetMinimumLevel(LogLevel.Warning))
            );
        await app.StartAsync();

        Assert.Empty(
            await new DescriptionLeaks(
                app,
                [
                    .. app.Services
                        .GetRequiredService<EndpointDataSource>()
                        .Endpoints
                        .OfType<RouteEndpoint>()
                        .Select(route => $"{route.RoutePattern.RawText}")
                        .Where(path => path.EndsWith("/openapi.json", StringComparison.Ordinal))
                ],
                [("", ""), ("ada:tea", ""), ("ada:tea", "admin"), ("bob:tea", ""), ("bob:tea", "admin")]
            ).ToListAsync()
        );
    }

    [Theory]
    [InlineData("RouteGroup", "Closed")]
    [InlineData("OpenForEveryone", "Closed")]
    [InlineData("Closed", "OpenForAdmin")]
    [InlineData("Closed", "Uncompressed")]
    [InlineData("Uncompressed", "RouteGroup", "Closed", "OpenForAdmin")]
    public async Task HaveEachDescribedRoute(params string[] blocks)
    {
        var bodies = new List<string>();
        foreach (var nesting in new AllPermutations<string>([.. blocks, "Described"]))
            bodies.Add(
                (
                    await new PathListingAnswers(
                        new HostAnswers(
                            new TestedApp(
                                new Routes(
                                    new OpenApiRoute(),
                                    new UnmarkedGroup(
                                        "/tea",
                                        new NestedRoute([.. nesting, "Get"], new ShopTokenLogin())
                                    )
                                )
                            )
                        )
                    ).Answer("/openapi.json")
                ).Body
            );

        Assert.All(bodies, body => Assert.StartsWith("/tea", body));
    }

    [Theory]
    [InlineData("orders")]
    [InlineData("Order")]
    [InlineData("Staff")]
    [InlineData("BasicAuthLogin")]
    [InlineData("401")]
    public async Task BringNothingOfMissingRoute(string word) =>
        Assert.DoesNotContain(
            word,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new OpenApiRoute(),
                            new Post("/cups", (Cup cup) => cup),
                            new Closed(
                                new BasicAuthLogin(new GivenSettings(("ClientId", "ada"), ("Secret", "tea"))),
                                new Get("/orders", [Tags("Staff")] () => new Order(Guid.Empty))
                            )
                        )
                    )
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task NumberNoNameOfMissingRoute() =>
        Assert.Equal(
            "\"getOrders\"",
            (
                await new JsonPartAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new Routes(
                                new OpenApiRoute(),
                                new Closed(
                                    new ShopTokenLogin(),
                                    new Get("/staff", [EndpointName("getOrders")] () => "Green tea")
                                ),
                                new Get("/orders", () => "Green tea")
                            )
                        )
                    ),
                    "paths",
                    "/orders",
                    "get",
                    "operationId"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task StayMissingInLogOfEqualRoutes()
    {
        var log = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new OpenApiRoute(),
                    new Get("/orders/{id:int}", () => "Green tea"),
                    new Closed(new ShopTokenLogin(), new Get("/orders/{name}", () => "Black tea"))
                ),
                new AsIngredient(builder =>
                    builder.Logging.AddProvider(
                        new GivenLoggerProvider(new MessageNotingLogger(log))
                    )
                )
            )
        ).Answer("/openapi.json");

        Assert.DoesNotContain(log, line => line.Contains("only one of the routes"));
    }

    [Theory]
    [InlineData("/openapi.json", "/theirs /ours")]
    [InlineData("/guests/openapi.json", "/ours")]
    public async Task FollowFallbackPolicy(string description, string paths) =>
        Assert.Equal(
            paths,
            (
                await new PathListingAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new Routes(
                                new OpenApiRoute(),
                                new Open(
                                    new EveryoneAccess(),
                                    new UnmarkedGroup("/guests", new OpenApiRoute()),
                                    new Get("/ours", () => "Green tea")
                                ),
                                new Get("/theirs", () => "Green tea")
                            ),
                            new AsIngredient(builder =>
                                builder.Services.AddAuthorization(options =>
                                    options.FallbackPolicy =
                                        new AuthorizationPolicyBuilder()
                                            .RequireAssertion(_ => true)
                                            .Build()
                                )
                            )
                        )
                    )
                ).Answer(description)
            ).Body
        );

    [Fact]
    public async Task StayMissingWithOwnChoiceOfFeature() =>
        Assert.Equal(
            "/orders",
            (
                await new PathListingAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new Routes(
                                new OpenApiRoute(new PathChoosingFeature("orders")),
                                new Get("/tea", () => "Green tea"),
                                new Get("/orders", () => "Green tea"),
                                new Closed(new ShopTokenLogin(), new Get("/orders/closed", () => "Green tea"))
                            )
                        )
                    )
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task IgnoreDocumentNameOfRequest() =>
        Assert.Equal(
            "/tea",
            (
                await new PathListingAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new Routes(new OpenApiRoute(), new Get("/tea", () => "Green tea"))
                        )
                    )
                ).Answer("/openapi.json?DocumentName=v1")
            ).Body
        );
}
