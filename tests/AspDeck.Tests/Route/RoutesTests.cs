using System.Net;
using System.Security.Claims;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Access;
using AspDeck.Tests.Host;
using AspDeck.Tests.Login;
using AspDeck.Tests.OpenApi;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Infrastructure;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class RoutesTests
{
    [Fact]
    public async Task RefusesSecondOneBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(new Get("/orders", () => "orders")),
                new Routes(new Get("/invoices", () => "invoices"))
            );

        Assert.Contains(
            "Routes, Routes",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesRepeatedParameterBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new RouteGroup(
                        "/orders/{id}",
                        new RouteGroup(
                            "/lines",
                            new Get("/{id}", (int id) => id)
                        )
                    )
                )
            );

        Assert.Contains(
            "/orders/{id}/lines/{id}",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesParameterMissingInPath()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new RouteGroup(
                        "/orders",
                        new Get("/lines", ([FromRoute] int number) => number)
                    )
                )
            );

        Assert.Contains(
            "'number'",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task BuildsRouteOnce()
    {
        var builds = 0;
        await new HostAnswers(
            new TestedApp(
                new AsIngredient(builder => builder.Services.AddAuthorization()),
                new Routes(
                    new AsRoute(
                        _ => { },
                        endpoints =>
                        {
                            var group = endpoints.MapGroup("/shop");
                            IEndpointConventionBuilder conventions = group;
                            conventions.Add(_ => builds++);
                            group.MapGet("/orders", () => "orders");
                        }
                    )
                )
            )
        ).Answer("/shop/orders");

        Assert.Equal(1, builds);
    }

    [Theory]
    [InlineData("alone")]
    [InlineData("in a group")]
    public async Task RefusesLateAuthorizationOfRoute(string place)
    {
        var keptRoutes = new List<RouteHandlerBuilder>();
        using var app =
            new TestedApp(
                new Routes(
                    new AsRoute(
                        _ => { },
                        endpoints =>
                            keptRoutes.Add(
                                place == "alone"
                                    ? endpoints.MapGet("/orders", () => "Green tea")
                                    : endpoints
                                        .MapGroup("/shop")
                                        .MapGet("/orders", () => "Green tea")
                            )
                    )
                ),
                new AsIngredient(
                    Place.Routes,
                    _ => keptRoutes.Single().RequireAuthorization()
                )
            );

        Assert.Contains(
            "Conventions cannot be added",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task IgnoresLateAuthorizationOfGroup()
    {
        var groups = new List<RouteGroupBuilder>();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new AsRoute(
                            _ => { },
                            endpoints =>
                            {
                                groups.Add(endpoints.MapGroup("/shop"));
                                groups[0].MapGet("/orders", () => "Green tea");
                            }
                        )
                    ),
                    new AsIngredient(
                        Place.Routes,
                        _ => groups[0].RequireAuthorization()
                    )
                )
            ).Answer("/shop/orders")
        );
    }

    [Fact]
    public async Task IgnoresLateRouteOfGroup()
    {
        var groups = new List<RouteGroupBuilder>();

        Assert.Equal(
            HttpStatusCode.NotFound,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new AsRoute(
                                _ => { },
                                endpoints =>
                                {
                                    groups.Add(endpoints.MapGroup("/shop"));
                                    groups[0].MapGet("/orders", () => "Green tea");
                                }
                            )
                        ),
                        new AsIngredient(
                            Place.Routes,
                            _ => groups[0].MapGet("/teas", () => "Green tea")
                        )
                    )
                ).Answer("/shop/teas")
            ).Status
        );
    }

    [Theory]
    [InlineData("in the routes")]
    [InlineData("beside the routes")]
    public async Task AnswersControllerAddedLater(string place)
    {
        using var arrival = new CancellationTokenSource();
        var controllers = new ControllersRoute();
        using var app =
            new TestedApp(
                new AsIngredient(builder =>
                    {
                        controllers.Configure(builder);
                        builder.Services
                            .AddSingleton<IActionDescriptorProvider>(new LateActionProvider(arrival.Token))
                            .AddSingleton<IActionDescriptorChangeProvider>(new OneChangeProvider(arrival.Token));
                    }
                ),
                new Routes(
                    new Get("/orders", () => "orders"),
                    place == "in the routes"
                        ? new AsRoute(_ => { }, controllers.Map)
                        : new JoinedRoute()
                ),
                new AsIngredient(
                    Place.Routes,
                    webApp =>
                    {
                        if (place == "beside the routes")
                            controllers.Map(webApp);
                    }
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        await client.GetStringAsync("/orders");
        await arrival.CancelAsync();

        Assert.Equal(
            "Green tea",
            await client.GetStringAsync("/shop")
        );
    }

    [Theory]
    [InlineData("of AspDeck")]
    [InlineData("of ASP.NET")]
    public async Task NamesRouteOfUnwritableAnswer(string kind)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/orders", () => "orders"),
                    new RouteGroup(
                        "/shop",
                        kind == "of AspDeck"
                            ? new Get("/price", () => new TwiceNamedPrice(1m, 2m))
                            : new AsRoute(
                                _ => { },
                                endpoints => endpoints.MapGet("/price", () => new TwiceNamedPrice(1m, 2m))
                            )
                    )
                )
            );

        Assert.StartsWith(
            "The route GET /shop/price cannot be built.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task NamesFaultBehindRouteWithBody()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/orders", (NewOrder order) => order.Item),
                    new Get("/me", (User user) => user.Name)
                )
            );

        Assert.Contains(
            "/me takes a User and is open for everyone",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task TellsWhyBodyIsUnreadable()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/price", (TwiceNamedPrice price) => $"{price.Net}")
                )
            );

        Assert.StartsWith(
            "The route POST /price cannot be built. The JSON property name",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("alone")]
    [InlineData("optional")]
    [InlineData("in a record")]
    [InlineData("in a group")]
    [InlineData("in an Open")]
    [InlineData("in an Open of a Closed")]
    [InlineData("with [AllowAnonymous]")]
    [InlineData("with [AllowAnonymous] and [Authorize]")]
    [InlineData("in an Open, with [AllowAnonymous] and [Authorize]")]
    [InlineData("from a login")]
    public async Task RefusesUserInRouteForEveryone(string place)
    {
        var route = new Get("/me", (User user) => user.Name);
        using var app =
            new TestedApp(
                new Routes(
                    new CookieRoute("Cookies"),
                    place switch
                    {
                        "alone" => route,
                        "optional" => new Get("/me", (User? user) => $"{user}"),
                        "in a record" => new Get("/me", ([AsParameters] UserVisit visit) => visit.User.Name),
                        "in a group" => new RouteGroup("/people", route),
                        "in an Open" => new Open(new EveryoneAccess(), route),
                        "in an Open of a Closed" =>
                            new Closed(
                                new CookieReadingLogin(),
                                new Open(new EveryoneAccess(), route)
                            ),
                        "with [AllowAnonymous]" => new Get("/me", [AllowAnonymous] (User user) => user.Name),
                        "with [AllowAnonymous] and [Authorize]" =>
                            new Get("/me", [AllowAnonymous] [Authorize] (User user) => user.Name),
                        "in an Open, with [AllowAnonymous] and [Authorize]" =>
                            new Open(
                                new EveryoneAccess(),
                                new Get("/me", [AllowAnonymous] [Authorize] (User user) => user.Name)
                            ),
                        _ => new Closed(new RouteBringingLogin(route))
                    }
                )
            );

        Assert.Contains(
            "/me takes a User and is open for everyone",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("/closed")]
    [InlineData("/role")]
    [InlineData("/authorize")]
    [InlineData("/authorize-in-open")]
    [InlineData("/requirement-in-open")]
    [InlineData("/fallback")]
    public async Task AsksForLoginAheadOfUser(string path) =>
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new HostAnswers(
                new TestedApp(
                    new AsIngredient(builder =>
                        builder.Services.AddAuthorization(options => options.FallbackPolicy = options.DefaultPolicy)
                    ),
                    new Routes(
                        new CookieRoute("Cookies"),
                        new Closed(
                            new CookieReadingLogin(),
                            new Get("/closed", (User user) => user)
                        ),
                        new Closed(
                            new CookieReadingLogin(),
                            new Open(
                                new EveryoneAccess(),
                                new Open(
                                    new RoleAccess("editor"),
                                    new Get("/role", (User user) => user)
                                )
                            )
                        ),
                        new Get("/authorize", [Authorize] (User user) => user),
                        new Open(
                            new EveryoneAccess(),
                            new Get("/authorize-in-open", [Authorize] (User user) => user)
                        ),
                        new Open(
                            new EveryoneAccess(),
                            new Get("/requirement-in-open", [LoginRequirementData] (User user) => user)
                        ),
                        new Get("/fallback", (User user) => user)
                    )
                )
            ).Answer(path)
        );

    [Fact]
    public async Task HandsUserOfDefaultPolicyBesideRequirement() =>
        Assert.Contains(
            "\"name\":\"Ada\"",
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new AsIngredient(builder =>
                            {
                                builder.Services.PostConfigure<AuthenticationOptions>(options =>
                                    options.DefaultScheme = "Nobody"
                                );
                                builder.Services.AddAuthorization(options =>
                                    options.DefaultPolicy =
                                        new AuthorizationPolicyBuilder("Cookies")
                                            .RequireAuthenticatedUser()
                                            .Build()
                                );
                                builder.Services
                                    .AddAuthentication()
                                    .AddCookie("Nobody");
                            }
                        ),
                        new Routes(
                            new CookieRoute(
                                new ClaimsIdentity(
                                    [
                                        new Claim("sub", "42"),
                                        new Claim("name", "Ada"),
                                        new Claim(ClaimTypes.Role, "editor")
                                    ],
                                    "Cookies"
                                )
                            ),
                            new Open(
                                new RoleAccess("editor"),
                                new Get("/me", [LoginRequirementData] (User user) => user)
                            )
                        )
                    )
                ).Answer("/me")
            ).Body
        );

    [Fact]
    public async Task AsksPolicyProviderForFallback() =>
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new HostAnswers(
                    new TestedApp(
                        new AsIngredient(builder =>
                            {
                                builder.Services
                                    .AddAuthentication("Cookies")
                                    .AddCookie("Cookies");
                                builder.Services.AddSingleton<IAuthorizationPolicyProvider>(services =>
                                    new LoginFallbackProvider(services.GetRequiredService<IOptions<AuthorizationOptions>>())
                                );
                            }
                        ),
                        new Routes(new Get("/me", (User user) => user))
                    )
                ).Answer("/me")
            ).Status
        );
}
