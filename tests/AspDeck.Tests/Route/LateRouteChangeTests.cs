using System.Net;
using AspDeck.Access;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.OpenApi;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Ingredient;
using AspDeck.Tests.Login;
using AspDeck.Tests.OpenApi;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Xunit;

namespace AspDeck.Tests.Route;

/// <summary>
/// If another ingredient changes a route, it counts as if the route had been that way from the beginning.
/// </summary>
public sealed class LateRouteChangeTests
{
    [Theory]
    [InlineData("behind the routes")]
    [InlineData("ahead of the routes")]
    public async Task ClosesGroup(string place)
    {
        var groups = new List<RouteGroupBuilder>();
        var routes =
            new Routes(
                new AsRoute(
                    _ => { },
                    endpoints =>
                    {
                        groups.Add(endpoints.MapGroup("/admin"));
                        groups[0].MapGet("/users", () => "Ada");
                    }
                ),
                new GivenClientLogin("ada", "green tea")
                    .Route()
            );
        var login = new AsIngredient(Place.Routes, _ => groups[0].RequireAuthorization());

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new HostAnswers(
                    place == "behind the routes"
                        ? new TestedApp(routes, login)
                        : new TestedApp(login, routes)
                ).Answer("/admin/users")
            ).Status
        );
    }

    [Theory]
    [InlineData("a route")]
    [InlineData("a group")]
    [InlineData("a group in a RouteGroup")]
    public async Task ClosesOpenRoute(string target) =>
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new HostAnswers(
                    new TestedApp(
                        new LateChangedRoutes(
                            group =>
                                new RouteGroup(
                                    target == "a group in a RouteGroup" ? "/shop" : "",
                                    new GivenClientLogin("ada", "green tea")
                                        .Route(),
                                    group
                                ),
                            (group, orders) =>
                            {
                                if (target == "a route")
                                    orders.RequireAuthorization();
                                else
                                    group.RequireAuthorization();
                            }
                        )
                    )
                ).Answer(target == "a group in a RouteGroup" ? "/shop/orders" : "/orders")
            ).Status
        );

    [Fact]
    public async Task ClosesControllers()
    {
        var controllers = new List<ControllerActionEndpointConventionBuilder>();

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new GivenClientLogin("ada", "green tea")
                                .Route(),
                            new AsRoute(
                                new ControllersRoute().Configure,
                                endpoints =>
                                    controllers.Add(endpoints.MapControllers())
                            )
                        ),
                        new AsIngredient(Place.Routes, _ => controllers[0].RequireAuthorization())
                    )
                ).Answer("/shop")
            ).Status
        );
    }

    [Fact]
    public async Task ClosesGroupThatWasRead() =>
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new HostAnswers(
                    new TestedApp(
                        new ReadEndpoints(),
                        new LateChangedRoutes(
                            group =>
                                new JoinedRoute(
                                    new GivenClientLogin("ada", "green tea")
                                        .Route(),
                                    group
                                ),
                            group => group.RequireAuthorization()
                        )
                    )
                ).Answer("/orders")
            ).Status
        );

    [Fact]
    public async Task RefusesFaultInGroupThatWasRead()
    {
        using var app =
            new TestedApp(
                new ReadEndpoints(),
                new LateChangedRoutes(
                    group => new Closed(new RoleGivingCookieLogin(), group),
                    group => group.AllowAnonymous()
                )
            );

        Assert.Contains(
            "is in a Closed and has an [AllowAnonymous]",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("the group", "in a Closed")]
    [InlineData("the route", "in a Closed")]
    [InlineData("the group", "in an Open of a Closed")]
    [InlineData("the route", "in an Open of a Closed")]
    [InlineData("the group", "in a RouteGroup of a Closed")]
    [InlineData("a further route", "in a Closed")]
    public async Task RefusesAllowAnonymousInClosed(string target, string place)
    {
        using var app =
            new TestedApp(
                new LateChangedRoutes(
                    group =>
                        new Closed(
                            new RoleGivingCookieLogin(),
                            place == "in an Open of a Closed"
                                ? new Open(new RoleAccess("admin"), group)
                                : new RouteGroup(place == "in a Closed" ? "" : "/shop", group)
                        ),
                    (group, orders) =>
                    {
                        if (target == "the group")
                            group.AllowAnonymous();
                        else if (target == "the route")
                            orders.AllowAnonymous();
                        else
                            group
                                .MapGet("/teas", () => "Green tea")
                                .AllowAnonymous();
                    }
                )
            );

        Assert.Contains(
            "is in a Closed and has an [AllowAnonymous]",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task OpensOpenByAllowAnonymous() =>
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await new HostAnswers(
                    new TestedApp(
                        new TestLogin("ada", "guest"),
                        new LateChangedRoutes(
                            group => new Open(new RoleAccess("admin"), group),
                            group => group.AllowAnonymous()
                        )
                    )
                ).Answer("/orders")
            ).Status
        );

    [Fact]
    public async Task StaysClosedToAllowAnonymousInFinally()
    {
        var groups = new List<IEndpointConventionBuilder>();
        var closed = new Closed(new RoleGivingCookieLogin(), new Get("/orders", () => "Green tea"));

        Assert.Equal(
            HttpStatusCode.InternalServerError,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new AsRoute(
                                closed.Configure,
                                endpoints =>
                                {
                                    var group = endpoints.MapGroup("");
                                    groups.Add(group);
                                    closed.Map(group);
                                }
                            )
                        ),
                        new AsIngredient(
                            Place.Routes,
                            _ => groups[0].Finally(endpoint => endpoint.Metadata.Add(new AllowAnonymousAttribute()))
                        )
                    )
                ).Answer("/orders")
            ).Status
        );
    }

    [Theory]
    [InlineData("in a Closed", "/teas", HttpStatusCode.Unauthorized)]
    [InlineData("in a RouteGroup of a Closed", "/shop/teas", HttpStatusCode.Unauthorized)]
    [InlineData("in an Open of a Closed", "/teas", HttpStatusCode.Unauthorized)]
    [InlineData("in an Open", "/teas", HttpStatusCode.Unauthorized)]
    [InlineData("in a RouteGroup of an Open", "/shop/teas", HttpStatusCode.Unauthorized)]
    [InlineData("in a RouteGroup", "/shop/teas", HttpStatusCode.OK)]
    public async Task GivesFurtherRouteAccessOfGroup(string place, string path, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new LateChangedRoutes(
                            group =>
                                place switch
                                {
                                    "in a Closed" => new Closed(new GivenClientLogin("ada", "green tea"), group),
                                    "in a RouteGroup of a Closed" =>
                                        new Closed(new GivenClientLogin("ada", "green tea"), new RouteGroup("/shop", group)),
                                    "in an Open of a Closed" =>
                                        new Closed(
                                            new GivenClientLogin("ada", "green tea"),
                                            new Open(new RoleAccess("admin"), group)
                                        ),
                                    "in an Open" =>
                                        new JoinedRoute(
                                            new GivenClientLogin("ada", "green tea")
                                                .Route(),
                                            new Open(new RoleAccess("admin"), group)
                                        ),
                                    "in a RouteGroup of an Open" =>
                                        new JoinedRoute(
                                            new GivenClientLogin("ada", "green tea")
                                                .Route(),
                                            new Open(new RoleAccess("admin"), new RouteGroup("/shop", group))
                                        ),
                                    _ => new RouteGroup("/shop", group)
                                },
                            group => group.MapGet("/teas", () => "Green tea")
                        )
                    )
                ).Answer(path)
            ).Status
        );

    [Theory]
    [InlineData("admin", HttpStatusCode.OK)]
    [InlineData("guest", HttpStatusCode.Forbidden)]
    public async Task AsksRoleOnFurtherRoute(string role, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new TestLogin("ada", role),
                        new LateChangedRoutes(
                            group => new Open(new RoleAccess("admin"), group),
                            group => group.MapGet("/teas", () => "Green tea")
                        )
                    )
                ).Answer("/teas")
            ).Status
        );

    [Fact]
    public async Task InterceptsFurtherRoute() =>
        Assert.Equal(
            HttpStatusCode.Conflict,
            (
                await new HostAnswers(
                    new TestedApp(
                        new LateChangedRoutes(
                            group =>
                                new Intercepted(
                                    (request, _) =>
                                    {
                                        request.Response.StatusCode = StatusCodes.Status409Conflict;
                                        return Task.CompletedTask;
                                    },
                                    group
                                ),
                            group => group.MapGet("/teas", () => "Green tea")
                        )
                    )
                ).Answer("/teas")
            ).Status
        );

    [Theory]
    [InlineData("User", "/me takes a User and is open for everyone")]
    [InlineData("path", "The route /{id}/{id} cannot be built.")]
    [InlineData("answer", "The route GET /price cannot be built.")]
    [InlineData("login", "The route GET /cookie belongs to a login")]
    [InlineData("JsonBody", "JsonBody")]
    [InlineData("Closed", "is in a Closed inside another one")]
    public async Task RefusesFurtherRouteWithFault(string fault, string message)
    {
        var login = new RoleGivingCookieLogin();
        using var app =
            new TestedApp(
                new LateChangedRoutes(
                    group =>
                        new JoinedRoute(
                            new Closed(login, new Get("/", () => "Tea")),
                            group
                        ),
                    group =>
                        new JoinedRoute(
                            fault switch
                            {
                                "User" => new Get("/me", (User user) => user.Name),
                                "path" => new UnmarkedGroup("/{id}", new Get("/{id}", () => "Green tea")),
                                "answer" => new Get("/price", () => new TwiceNamedPrice(1m, 2m)),
                                "login" => new Get("/cookie", () => "Green tea"),
                                "JsonBody" =>
                                    new Get("/orders/new")
                                        .Taking(new JsonBody<NewOrder>())
                                        .Responding(order => order.Item, new Ok200()),
                                _ =>
                                    new Closed(
                                        login,
                                        new Closed(login, new Get("/me", () => "Ada"))
                                    )
                            }
                        ).Map(group)
                )
            );

        Assert.Contains(
            message,
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("in a Closed", "")]
    [InlineData("outside", "/teas")]
    public async Task DescribesFurtherRouteToItsReaders(string place, string paths) =>
        Assert.Equal(
            paths,
            (
                await new PathListingAnswers(
                    new HostAnswers(
                        new TestedApp(
                            new LateChangedRoutes(
                                group =>
                                    new JoinedRoute(
                                        new OpenApiRoute(),
                                        place == "outside" ? group : new Closed(new RoleGivingCookieLogin(), group)
                                    ),
                                (group, orders) =>
                                {
                                    orders.ExcludeFromDescription();
                                    group.MapGet("/teas", () => "Green tea");
                                }
                            )
                        )
                    )
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task CountsBesideUseEndpoints() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new HostAnswers(
                new TestedApp(
                    new LateChangedRoutes(
                        group => group,
                        group => group.MapGet("/teas", () => "Green tea")
                    ),
                    new AsIngredient(Place.Routes, webApp => webApp.UseEndpoints(_ => { }))
                )
            ).Answer("/teas")
        );

    [Fact]
    public async Task HasNoEffectOnceAppStarts()
    {
        var groups = new List<RouteGroupBuilder>();

        Assert.Equal(
            HttpStatusCode.OK,
            (
                await new HostAnswers(
                    new TestedApp(
                        new LateChangedRoutes(
                            group => new JoinedRoute(new CookieRoute("Cookies"), group),
                            group => groups.Add(group)
                        ),
                        new StartWarning(
                            "The group is closed.",
                            _ => groups[0].RequireAuthorization() == groups[0]
                        )
                    )
                ).Answer("/orders")
            ).Status
        );
    }
}
