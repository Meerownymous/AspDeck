using System.Net;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Access;
using AspDeck.Tests.Host;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Route;

public sealed class LoginVerifyingRouteTests
{
    [Fact]
    public async Task RefusesRoleInAppWithoutLogin()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new RouteGroup(
                        "/settings",
                        new Open(
                            new RoleAccess("admin"),
                            new Get("/theme", () => "dark")
                        )
                    )
                )
            );

        Assert.Contains(
            "GET /settings/theme",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesAccessWrittenByApp()
    {
        using var app =
            new TestedApp(
                new AsIngredient(builder => builder.Services.AddAuthentication()),
                new Routes(
                    new Open(
                        new ClientAccess("ada"),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );

        Assert.Contains(
            "GET /orders",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesRoleBesideLoginOfOtherRoutes()
    {
        using var app =
            new TestedApp(
                new BasicAuth(
                    new GivenSettings(("ClientId", "ada"), ("Secret", "green tea")),
                    new Get("/orders", () => "Green tea")
                ),
                new Routes(
                    new Open(
                        new RoleAccess("admin"),
                        new Get("/settings", () => "dark")
                    )
                )
            );

        Assert.Contains(
            "GET /settings",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task RefusesRoleBesideLoginsWithoutDefault()
    {
        using var app =
            new TestedApp(
                new AsIngredient(builder =>
                    builder.Services
                        .AddAuthentication()
                        .AddCookie("Staff")
                        .AddCookie("Guests")
                ),
                new Routes(
                    new Open(
                        new RoleAccess("admin"),
                        new Get("/settings", () => "dark")
                    )
                )
            );

        Assert.Contains(
            "GET /settings",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task AsksLateAccessOnSingleThread()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Open(
                        new LateRefusingAccess(),
                        new Get("/orders", () => "Green tea")
                    )
                )
            );

        // A deadlock ends in a TimeoutException.
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Task.Factory
                .StartNew(
                    () => app.StartAsync(),
                    CancellationToken.None,
                    TaskCreationOptions.None,
                    new ConcurrentExclusiveSchedulerPair().ExclusiveScheduler
                ).Unwrap()
                .WaitAsync(
                    TimeSpan.FromSeconds(10)
                )
        );
    }

    [Fact]
    public async Task LetsRouteForEveryonePass() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "dark"),
            await new TestedApp(
                new Routes(
                    new Open(
                        new RoleAccess("admin"),
                        new Get("/theme", [AllowAnonymous] () => "dark")
                    )
                )
            ).Answer("/theme")
        );

    [Fact]
    public async Task AcceptsBasicAuthAroundIt() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new TestedApp(
                new BasicAuth(
                    new GivenSettings(("ClientId", "ada"), ("Secret", "green tea")),
                    new Open(
                        new ClientAccess("ada"),
                        new Get("/orders", () => "Green tea")
                    )
                )
            ).Answer("/orders")
        );

    [Fact]
    public async Task AsksNoAccessBehindLogin() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "Green tea"),
            await new CredentialsSendingAnswers(
                "ada",
                "green tea",
                new TestedApp(
                    new BasicAuth(
                        new GivenSettings(("ClientId", "ada"), ("Secret", "green tea")),
                        new Open(
                            new FirstClaimAccess("ada"),
                            new Get("/orders", () => "Green tea")
                        )
                    )
                )
            ).Answer(new HttpRequestMessage(HttpMethod.Get, "/orders"))
        );

    [Fact]
    public async Task AcceptsLoginThatRouteNames() =>
        Assert.Equal(
            HttpStatusCode.Redirect,
            (
                await new TestedApp(
                    new AsIngredient(builder =>
                        builder.Services
                            .AddAuthentication()
                            .AddCookie("Staff")
                            .AddCookie("Guests")
                    ),
                    new Routes(
                        new Open(
                            new RoleAccess("admin"),
                            new Get("/settings", [Authorize(AuthenticationSchemes = "Staff")] () => "dark")
                        )
                    )
                ).Answer("/settings")
            ).Status
        );
}
