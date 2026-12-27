using System.Net;
using AspDeck.Access;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Access;
using AspDeck.Tests.Host;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Testing;

public sealed class TestLoginTests
{
    [Fact]
    public async Task RunsRequestAsUserWithRoles() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, """["ada","ada","editor","admin"]"""),
            await new HostAnswers(
                new TestedApp(
                    new TestLogin("ada", "editor", "admin"),
                    new Routes(new ClaimsRoute())
                )
            ).Answer("/claims")
        );

    [Fact]
    public async Task GivesNoUserToOtherApp() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "[]"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new ClaimsRoute())
                )
            ).Answer("/claims")
        );

    [Theory]
    [InlineData("editor", HttpStatusCode.OK)]
    [InlineData("reader", HttpStatusCode.Forbidden)]
    public async Task ChecksRoleBesideCookiesInEveryOrder(string role, HttpStatusCode status)
    {
        const int PERMUTATIONS_OF_THREE = 3 * 2;
        var statuses = new List<HttpStatusCode>();
        foreach (
            var ingredients in
            new AllPermutations<IIngredient>(
                new TestLogin("ada", role),
                new Routes(new Get("/drafts", [Authorize(Roles = "editor")] () => "Green tea")),
                new AsIngredient(builder =>
                    builder.Services
                        .AddAuthentication(options =>
                            {
                                options.DefaultAuthenticateScheme = "Cookies";
                                options.DefaultForbidScheme = "Cookies";
                            }
                        ).AddCookie("Cookies")
                )
            )
        )
        {
            statuses.Add(
                (
                    await new HostAnswers(new TestedApp(ingredients))
                        .Answer("/drafts")
                ).Status
            );
        }

        Assert.Equal(
            Enumerable.Repeat(status, PERMUTATIONS_OF_THREE),
            statuses
        );
    }

    [Theory]
    [InlineData("ada", HttpStatusCode.OK)]
    [InlineData("bob", HttpStatusCode.Forbidden)]
    public async Task AsksAccessBesideBasicAuth(string name, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new BasicAuthApp(
                        "green tea",
                        new TestLogin(name),
                        new Open(
                            new ClientAccess("ada"),
                            new Get("/orders", () => "Green tea")
                        )
                    )
                ).Answer("/orders")
            ).Status
        );

    [Fact]
    public async Task NeedsNoSecretForBasicAuth() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, """["bob","bob"]"""),
            await new HostAnswers(
                new BasicAuthApp("green tea", new TestLogin("bob"))
            ).Answer("/claims")
        );

    [Theory]
    [InlineData("editor", HttpStatusCode.OK)]
    [InlineData("reader", HttpStatusCode.Forbidden)]
    public async Task ChecksRoleInsideClosed(string role, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new BasicAuthApp(
                        "green tea",
                        new TestLogin("cem", role),
                        new Open(
                            new RoleAccess("editor"),
                            new Get("/drafts", [Authorize] () => "Green tea")
                        )
                    )
                ).Answer("/drafts")
            ).Status
        );

    [Fact]
    public async Task KeepsOnlyLoginOfAppAsItsDefault() =>
        Assert.Equal(
            HttpStatusCode.Redirect,
            (
                await new HostAnswers(
                    new TestedApp(
                        new TestLogin("ada"),
                        new AsIngredient(builder =>
                            builder.Services
                                .AddAuthentication()
                                .AddCookie("Cookies")
                        ),
                        new Routes(new Get("/login", () => Results.Challenge()))
                    )
                ).Answer("/login")
            ).Status
        );

    [Fact]
    public async Task RefusesSecondUserBeforeStart()
    {
        using var app = new TestedApp(new TestLogin("ada"), new TestLogin("bob"));

        Assert.Contains(
            "TestLogin, TestLogin",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
