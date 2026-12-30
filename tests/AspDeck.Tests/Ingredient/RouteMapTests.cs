using System.Net;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Login;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class RouteMapTests
{
    [Fact]
    public async Task MapsBehindEarlierPlaces()
    {
        var policies = new List<string>();

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new GivenClientLogin("ada", "green tea").Route(),
                            new AsRoute(
                                _ => { },
                                endpoints =>
                                {
                                    var users = endpoints.MapGet("/users", () => "Ada");
                                    foreach (var policy in policies)
                                        users.RequireAuthorization(policy);
                                }
                            )
                        ),
                        new AsIngredient(
                            builder =>
                                builder.Services
                                    .AddAuthorizationBuilder()
                                    .AddPolicy("known", policy => policy.RequireAuthenticatedUser()),
                            Place.BeforeRoute,
                            _ => policies.Add("known")
                        )
                    )
                ).Answer("/users")
            ).Status
        );
    }

    [Fact]
    public async Task LeavesDefaultPolicyOfOpenToIngredients() =>
        Assert.Equal(
            HttpStatusCode.Forbidden,
            (
                await new HostAnswers(
                    new TestedApp(
                        new AsIngredient(
                            Place.Routes,
                            webApp =>
                                webApp.Services
                                    .GetRequiredService<IOptions<AuthorizationOptions>>()
                                    .Value
                                    .DefaultPolicy =
                                        new AuthorizationPolicyBuilder()
                                            .RequireRole("admin")
                                            .Build()
                        ),
                        new TestLogin("ada", "guest"),
                        new Routes(
                            new Open(
                                new EveryoneAccess(),
                                new Get("/orders", [Authorize] () => "Green tea")
                            )
                        )
                    )
                ).Answer("/orders")
            ).Status
        );

    [Fact]
    public async Task RefusesLoginOfClosedInDefaultPolicyOfIngredient()
    {
        var login = new GivenClientLogin("ada", "green tea");
        using var app =
            new TestedApp(
                new AsIngredient(
                    Place.Routes,
                    webApp =>
                        webApp.Services
                            .GetRequiredService<IOptions<AuthorizationOptions>>()
                            .Value
                            .DefaultPolicy =
                                new AuthorizationPolicyBuilder(login.Schemes())
                                    .RequireAuthenticatedUser()
                                    .Build()
                ),
                new Routes(
                    new Closed(login, new Get("/orders", () => "Green tea"))
                )
            );

        Assert.Contains(
            "names the login of a Closed",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
