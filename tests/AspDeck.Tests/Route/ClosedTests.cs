using System.Net;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Login;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class ClosedTests
{
    [Theory]
    [InlineData("/products", HttpStatusCode.OK)]
    [InlineData("/orders", HttpStatusCode.Unauthorized)]
    [InlineData("/orders/7", HttpStatusCode.Unauthorized)]
    [InlineData("/orders/help", HttpStatusCode.OK)]
    [InlineData("/unknown", HttpStatusCode.NotFound)]
    public async Task ClosesGivenRoutesAlone(string path, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/products", () => "Green tea"),
                            new Closed(
                                new BasicAuthLogin(
                                    new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                                ),
                                new RouteGroup(
                                    "/orders",
                                    new Get("/", () => "Two green teas"),
                                    new Get("/{id}", (int id) => id),
                                    new Open(
                                        new EveryoneAccess(),
                                        new Get("/help", () => "Ask Ada")
                                    )
                                )
                            )
                        )
                    )
                ).Answer(path)
            ).Status
        );

    [Theory]
    [InlineData("/orders", "ada", "green tea", HttpStatusCode.OK)]
    [InlineData("/orders", "bob", "black tea", HttpStatusCode.Unauthorized)]
    [InlineData("/admin", "bob", "black tea", HttpStatusCode.OK)]
    [InlineData("/admin", "ada", "green tea", HttpStatusCode.Unauthorized)]
    [InlineData("/authorized", "ada", "green tea", HttpStatusCode.Unauthorized)]
    public async Task LetsInOwnClientAlone(string path, string clientId, string secret, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CredentialsSendingAnswers(
                    clientId,
                    secret,
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new BasicAuthLogin(
                                    new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                                ),
                                new Get("/orders", () => "Two green teas")
                            ),
                            new Closed(
                                new BasicAuthLogin(
                                    new GivenSettings(("ClientId", "bob"), ("Secret", "black tea"))
                                ),
                                new Get("/admin", () => "All orders")
                            ),
                            new Get("/authorized", [Authorize] () => "Green tea")
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
            ).Status
        );

    [Fact]
    public async Task ClosesEveryKindOfRoute()
    {
        foreach (
            var (method, route) in
            new (HttpMethod, IRoute)[]
            {
                (HttpMethod.Get, new Get("/orders", () => "Green tea")),
                (HttpMethod.Post, new Post("/orders", () => "Green tea")),
                (HttpMethod.Put, new Put("/orders", () => "Green tea")),
                (HttpMethod.Patch, new Patch("/orders", () => "Green tea")),
                (HttpMethod.Delete, new Delete("/orders", () => "Green tea")),
                (HttpMethod.Get, new AsRoute(_ => { }, endpoints => endpoints.MapGet("/orders", () => "Green tea"))),
                (
                    HttpMethod.Get,
                    new AsRoute(
                        _ => { },
                        endpoints =>
                        {
                            var orders = endpoints.MapGroup("/orders");
                            orders.MapGet("/", () => "Green tea");
                        }
                    )
                ),
                (
                    HttpMethod.Get,
                    new AsRoute(
                        _ => { },
                        endpoints => endpoints.MapFallback("/orders", () => "Green tea")
                    )
                )
            }
        )
        {
            Assert.Equal(
                new Answer(HttpStatusCode.Unauthorized, ""),
                await new HostAnswers(new BasicAuthApp("green tea", route))
                    .Answer(new HttpRequestMessage(method, "/orders"))
            );
        }
    }

    [Theory]
    [InlineData("/orders", HttpStatusCode.Unauthorized)]
    [InlineData("/admin", HttpStatusCode.Forbidden)]
    public async Task TurnsDownLoginOfApp(string path, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new Routes(
                            new CookieRoute("Cookies"),
                            new Closed(
                                new BasicAuthLogin(
                                    new GivenSettings(("ClientId", "bob"), ("Secret", "black tea"))
                                ),
                                new Get("/orders", () => "Two green teas"),
                                new Get("/admin", [Authorize(AuthenticationSchemes = "Cookies")] () => "All orders")
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
            ).Status
        );

    [Theory]
    [InlineData("/authorized")]
    [InlineData("/role")]
    public async Task KeepsItsLoginOutOfOtherRoutes(string path) =>
        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new RoleGivingCookieLogin("admin"),
                                new Get("/orders", () => "Two green teas")
                            ),
                            new Get("/authorized", [Authorize] () => "Green tea"),
                            new Get("/role", [Authorize(Roles = "admin")] () => "Green tea")
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
            ).Status
        );

    [Fact]
    public async Task LeavesLoginOfAppToOtherRoutes() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new CookieSendingAnswers(
                new TestedApp(
                    new Routes(
                        new CookieRoute("Cookies", "admin"),
                        new Open(
                            new RoleAccess("admin"),
                            new Get("/admin", () => "Green tea")
                        ),
                        new Closed(
                            new BasicAuthLogin(
                                new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                            ),
                            new Get("/orders", () => "Two green teas")
                        )
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, "/admin"))
        );

    [Theory]
    [InlineData("/orders", HttpStatusCode.OK)]
    [InlineData("/drafts", HttpStatusCode.OK)]
    [InlineData("/settings", HttpStatusCode.Redirect)]
    public async Task TakesLoginWrittenByApp(string path, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new RoleGivingCookieLogin("editor"),
                                new Get("/orders", () => "Green tea"),
                                new Open(
                                    new RoleAccess("editor"),
                                    new Get("/drafts", () => "Green tea")
                                ),
                                new Open(
                                    new RoleAccess("admin"),
                                    new Get("/settings", () => "dark")
                                )
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
            ).Status
        );

    [Theory]
    [InlineData("/orders")]
    [InlineData("/role")]
    [InlineData("/authorized")]
    public async Task TurnsDownCallerItsLoginDoesNotKnow(string path) =>
        Assert.Equal(
            HttpStatusCode.Redirect,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new Routes(
                            new Closed(
                                new UnknowingLogin(
                                    new RoleGivingCookieLogin("admin")
                                ),
                                new Get("/orders", () => "Green tea"),
                                new Open(
                                    new RoleAccess("admin"),
                                    new Get("/role", () => "Green tea")
                                ),
                                new Open(
                                    new EveryoneAccess(),
                                    new Get("/authorized", [Authorize] () => "Green tea")
                                )
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
            ).Status
        );

    [Theory]
    [InlineData("/orders")]
    [InlineData("/invoices")]
    public async Task SharesLoginWithOtherClosed(string path)
    {
        var login = new RoleGivingCookieLogin();

        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new CookieSendingAnswers(
                new TestedApp(
                    new Routes(
                        new Closed(login, new Get("/orders", () => "Green tea")),
                        new Closed(login, new Get("/invoices", () => "Green tea"))
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
        );
    }

    [Fact]
    public async Task StaysClosedBesideOpenFallbackPolicy() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new HostAnswers(
                new BasicAuthApp(
                    "green tea",
                    new AsIngredient(builder =>
                        builder.Services.AddAuthorization(options =>
                            {
                                options.DefaultPolicy =
                                    new AuthorizationPolicyBuilder()
                                        .RequireAssertion(_ => true)
                                        .Build();
                                options.FallbackPolicy = options.DefaultPolicy;
                            }
                        )
                    )
                )
            ).Answer("/claims")
        );

    [Fact]
    public async Task AddsLoginInsideGroups()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new RouteGroup(
                        "/shop",
                        new Open(
                            new EveryoneAccess(),
                            new Closed(
                                new BasicAuthLogin(
                                    new GivenSettings(("ClientId", "ada"))
                                ),
                                new Get("/orders", () => "Two green teas")
                            )
                        )
                    )
                )
            );

        Assert.Contains(
            "\"Secret\" is missing",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesClosedInside()
    {
        using var app =
            new BasicAuthApp(
                "green tea",
                new Closed(
                    new BasicAuthLogin(
                        new GivenSettings(("ClientId", "bob"), ("Secret", "black tea"))
                    ),
                    new Get("/orders", () => "Green tea")
                )
            );

        Assert.Contains(
            "GET /orders is in a Closed inside another one",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesAllowAnonymousInside()
    {
        using var app =
            new BasicAuthApp(
                "green tea",
                new Get("/orders", [AllowAnonymous] () => "Green tea")
            );

        Assert.Contains(
            "GET /orders is in a Closed and has an [AllowAnonymous]",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesAllowAnonymousInOpenInside()
    {
        using var app =
            new BasicAuthApp(
                "green tea",
                new Open(
                    new RoleAccess("admin"),
                    new Get("/orders", [AllowAnonymous] () => "Green tea")
                )
            );

        await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync());
    }
}
