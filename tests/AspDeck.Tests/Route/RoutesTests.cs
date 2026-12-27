using System.Net;
using System.Security.Claims;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Access;
using AspDeck.Tests.Host;
using AspDeck.Tests.Login;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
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
                    // The app has a login, and the route does not ask for it.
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
                        // The default scheme knows nobody, so the policy alone names the login.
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
                                    new LoginFallbackProvider(
                                        services.GetRequiredService<IOptions<AuthorizationOptions>>()
                                    )
                                );
                            }
                        ),
                        new Routes(new Get("/me", (User user) => user))
                    )
                ).Answer("/me")
            ).Status
        );
}
