using System.Net;
using AspDeck.Ingredient;
using AspDeck.OpenApi;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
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

    [Fact]
    public async Task WorksInAnyOrder()
    {
        var names = new List<string>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new OpenApiDescription(new ShopTitleFeature()),
                new Routes(new Get("/tea", () => "Green tea")),
                new Json(options => options.WriteIndented = true),
                new Health()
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
