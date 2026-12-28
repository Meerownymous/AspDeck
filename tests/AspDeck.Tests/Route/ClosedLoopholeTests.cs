using System.Net;
using System.Security.Claims;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Access;
using AspDeck.Tests.Host;
using AspDeck.Tests.Login;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Route;

/// <summary>
/// Ways of ASP.NET around a login, none of which opens a Closed.
/// </summary>
public sealed class ClosedLoopholeTests
{
    [Fact]
    public async Task StaysClosedToShortCircuit() =>
        Assert.Equal(
            HttpStatusCode.InternalServerError,
            (
                await new HostAnswers(
                    new BasicAuthApp(
                        "green tea",
                        new AsRoute(
                            _ => { },
                            endpoints =>
                                endpoints
                                    .MapGet("/orders", () => "Green tea")
                                    .ShortCircuit()
                        )
                    )
                ).Answer("/orders")
            ).Status
        );

    [Fact]
    public async Task StaysClosedToShortCircuitInOpen() =>
        Assert.Equal(
            HttpStatusCode.InternalServerError,
            (
                await new HostAnswers(
                    new BasicAuthApp(
                        "green tea",
                        new Open(
                            new RoleAccess("admin"),
                            new AsRoute(
                                _ => { },
                                endpoints =>
                                    endpoints
                                        .MapGet("/orders", () => "Green tea")
                                        .ShortCircuit()
                            )
                        )
                    )
                ).Answer("/orders")
            ).Status
        );

    [Fact]
    public async Task StaysClosedToAllowAnonymousAddedAroundIt()
    {
        var closed =
            new Closed(
                new RoleGivingCookieLogin(),
                new Get("/orders", () => "Green tea")
            );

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
                                    AllowAnonymousAtLast(group);
                                    closed.Map(group);
                                }
                            )
                        )
                    )
                ).Answer("/orders")
            ).Status
        );

        void AllowAnonymousAtLast(IEndpointConventionBuilder group) =>
            group.Finally(endpoint =>
                endpoint.Metadata.Add(new AllowAnonymousAttribute())
            );
    }

    [Fact]
    public async Task StaysClosedToAccessInMetadata() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new HostAnswers(
                new BasicAuthApp(
                    "green tea",
                    new AsRoute(
                        _ => { },
                        endpoints =>
                            endpoints
                                .MapGet("/orders", () => "Green tea")
                                .WithMetadata(new ClientAccess("bob"))
                    )
                )
            ).Answer("/orders")
        );

    [Fact]
    public async Task RefusesHandOverToController()
    {
        using var app =
            new BasicAuthApp(
                "green tea",
                new AsRoute(
                    builder => builder.Services.AddControllers(),
                    endpoints => endpoints.MapFallbackToController("Index", "Orders")
                )
            );

        Assert.Contains(
            "hands its requests to another endpoint",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task HandsNoCookieToUserOfApp() =>
        // ASP.NET takes the default of the last login for a sign-in without a name.
        Assert.Equal(
            HttpStatusCode.Redirect,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new Routes(
                            new AsRoute(
                                builder =>
                                    builder.Services
                                        .AddAuthentication("App")
                                        .AddCookie("App"),
                                _ => { }
                            ),
                            new Get(
                                "/cookie",
                                () =>
                                    Results.SignIn(
                                        new ClaimsPrincipal(
                                            new ClaimsIdentity("App")
                                        )
                                    )
                            ),
                            new Closed(
                                new LoginWithoutRoutes(
                                    new CarelessLogin()
                                ),
                                new Get("/staff", () => "Green tea")
                            )
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, "/staff"))
            ).Status
        );

    [Theory]
    [InlineData("/authorized", HttpStatusCode.Unauthorized)]
    [InlineData("/shop/staff", HttpStatusCode.Redirect)]
    public async Task KeepsUnnamedSchemeOfItsLoginOut(string path, HttpStatusCode status) =>
        // The login brings /cookie, and no group moves it.
        Assert.Equal(
            status,
            (
                await new CookieSendingAnswers(
                    new TestedApp(
                        new Routes(
                            new RouteGroup(
                                "/shop",
                                new Open(
                                    new RoleAccess("admin"),
                                    new Closed(
                                        new CarelessLogin(),
                                        new Get("/staff", () => "Green tea")
                                    )
                                )
                            ),
                            new Get("/authorized", [Authorize] () => "Green tea")
                        )
                    )
                ).Answer(new HttpRequestMessage(HttpMethod.Get, path))
            ).Status
        );

    [Fact]
    public async Task RefusesItsLoginAsDefaultPolicy()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(
                        new RoleGivingCookieLogin(),
                        new Get("/orders", () => "Green tea")
                    )
                ),
                new AsIngredient(builder =>
                    builder.Services.AddAuthorization(options =>
                        options.DefaultPolicy =
                            new AuthorizationPolicyBuilder("Cookies")
                                .RequireAuthenticatedUser()
                                .Build()
                    )
                )
            );

        Assert.Contains(
            "names the login of a Closed",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesLoginWithHiddenSchemes()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Closed(
                        new HiddenSchemeLogin(),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );

        Assert.Contains(
            "cannot see its schemes",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
