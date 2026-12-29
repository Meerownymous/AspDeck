using System.Collections.Concurrent;
using System.Net;
using System.Security.Claims;
using AspDeck.Access;
using AspDeck.Feature;
using AspDeck.Ingredient;
using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Testing;
using AspDeck.Tests.Access;
using AspDeck.Tests.Host;
using AspDeck.Tests.Logger;
using AspDeck.Tests.Login;
using AspDeck.Tests.Role;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.TestHost;
using Xunit;

namespace AspDeck.Tests.Ingredient;

public sealed class RolesTests
{
    [Fact]
    public async Task LoseEffectAtNextRequest()
    {
        var roles = new ConcurrentQueue<string>(["admin"]);
        using var app =
            new TestedApp(
                new TestLogin("ada"),
                new Roles(_ => roles.ToArray()),
                new Routes(
                    new Open(
                        new RoleAccess("admin"),
                        new Get("/settings", () => "dark")
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var before = await client.GetAsync("/settings");
        roles.Clear();
        using var after = await client.GetAsync("/settings");

        Assert.Equal(
            (HttpStatusCode.OK, HttpStatusCode.Forbidden),
            (before.StatusCode, after.StatusCode)
        );
    }

    [Theory]
    [InlineData("/drafts", HttpStatusCode.OK)]
    [InlineData("/settings", HttpStatusCode.OK)]
    [InlineData("/attribute", HttpStatusCode.OK)]
    [InlineData("/own", HttpStatusCode.OK)]
    [InlineData("/both", HttpStatusCode.OK)]
    [InlineData("/invoices", HttpStatusCode.Forbidden)]
    public async Task CountBesideRolesOfLogin(string path, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Open(new RoleAccess("editor"), new Get("/drafts", () => "Green tea")),
                            new Open(new RoleAccess("admin"), new Get("/settings", () => "dark")),
                            new Get("/attribute", [Authorize(Roles = "admin")] () => "Green tea"),
                            new Open(new NamedAdminAccess("ada"), new Get("/own", () => "Green tea")),
                            new Open(
                                new RoleAccess("editor"),
                                new Open(new RoleAccess("admin"), new Get("/both", () => "Green tea"))
                            ),
                            new Open(new RoleAccess("accountant"), new Get("/invoices", () => "Green tea"))
                        ),
                        new Roles(user => Task.FromResult(new[] { user.Name == "ada" ? "admin" : "accountant" })),
                        new TestLogin("ada", "editor")
                    )
                ).Answer(path)
            ).Status
        );

    [Theory]
    [InlineData("/hello")]
    [InlineData("/help")]
    [InlineData("/orders")]
    [InlineData("/authorized")]
    [InlineData("/ada")]
    [InlineData("/anonymous")]
    [InlineData("/anonymous-role")]
    public async Task AskNoSourceWithoutRole(string path)
    {
        var askedNames = new ConcurrentQueue<string>();

        Assert.Equal(
            (HttpStatusCode.OK, 0),
            (
                (
                    await new HostAnswers(
                        new TestedApp(
                            new TestLogin("ada"),
                            new Roles(new NameNotingRoleSource(askedNames, "admin")),
                            new Routes(
                                new Get("/hello", () => "Green tea"),
                                new Closed(
                                    new BasicAuthLogin(
                                        new GivenSettings(("ClientId", "ada"), ("Secret", "green tea"))
                                    ),
                                    new Get("/orders", () => "Green tea"),
                                    new Open(new EveryoneAccess(), new Get("/help", () => "Green tea"))
                                ),
                                new Get("/authorized", [Authorize] () => "Green tea"),
                                new Open(new ClientAccess("ada"), new Get("/ada", () => "Green tea")),
                                new Open(new RoleAccess("admin"), new Get("/anonymous", [AllowAnonymous] () => "Green tea")),
                                new Get("/anonymous-role", [AllowAnonymous, Authorize(Roles = "admin")] () => "Green tea")
                            )
                        )
                    ).Answer(path)
                ).Status,
                askedNames.Count
            )
        );
    }

    [Fact]
    public async Task AskOnceForSeveralRules()
    {
        var askedNames = new ConcurrentQueue<string>();
        await new HostAnswers(
            new TestedApp(
                new TestLogin("ada"),
                new Roles(new NameNotingRoleSource(askedNames, "admin")),
                new Routes(
                    new Open(
                        new RoleAccess("admin", "editor"),
                        new Open(
                            new RoleAccess("admin"),
                            new Get("/settings", [Authorize(Roles = "admin")] () => "dark")
                        )
                    )
                )
            )
        ).Answer("/settings");

        Assert.Equal(["ada"], askedNames);
    }

    [Fact]
    public async Task AskNoSourceWithoutLogin()
    {
        var askedNames = new ConcurrentQueue<string>();

        Assert.Equal(
            (HttpStatusCode.Unauthorized, 0),
            (
                (
                    await new HostAnswers(
                        new BasicAuthApp(
                            "green tea",
                            new Roles(new NameNotingRoleSource(askedNames, "admin")),
                            new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                        )
                    ).Answer("/settings")
                ).Status,
                askedNames.Count
            )
        );
    }

    [Fact]
    public async Task BelongToUserOfClosed()
    {
        var askedNames = new ConcurrentQueue<string>();

        Assert.Equal(
            (HttpStatusCode.OK, 1, true),
            (
                (
                    await new CookieSendingAnswers(
                        new TestedApp(
                            new Roles(new NameNotingRoleSource(askedNames, "admin")),
                            new Routes(
                                new CookieRoute(
                                    new ClaimsIdentity([new Claim("sub", "1"), new Claim("name", "bob")], "Other"),
                                    new ClaimsIdentity([new Claim("sub", "2"), new Claim("name", "ada")], "Cookies")
                                ),
                                new Closed(
                                    new CookieReadingLogin(),
                                    new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                                )
                            )
                        )
                    ).Answer("/settings")
                ).Status,
                askedNames.Count,
                askedNames.Contains("ada")
            )
        );
    }

    [Fact]
    public async Task KeepRouteClosedIfSourceFails() =>
        Assert.Equal(
            HttpStatusCode.InternalServerError,
            (
                await new HostAnswers(
                    new TestedApp(
                        new TestLogin("ada", "admin"),
                        new Roles(string[] (_) => throw new TimeoutException()),
                        new Routes(
                            new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                        )
                    )
                ).Answer("/settings")
            ).Status
        );

    [Fact]
    public async Task GetTokenOfRequest()
    {
        using var cancellation = new CancellationTokenSource();
        var tokens = new ConcurrentQueue<CancellationToken>();
        await new HostAnswers(
            new AbortableApp(
                cancellation.Token,
                new TestLogin("ada"),
                new Roles(new TokenNotingRoleSource(tokens, "admin")),
                new Routes(
                    new Open(new RoleAccess("admin"), new Get("/settings", () => "dark"))
                )
            )
        ).Answer("/settings");

        Assert.Equal([cancellation.Token], tokens);
    }

    [Fact]
    public async Task KeepRouteClosedAndLogQuietIfBrowserLeaves()
    {
        using var cancellation = new CancellationTokenSource();
        var messages = new ConcurrentQueue<string>();
        var answers = new ConcurrentQueue<string>();
        var end = new TaskCompletionSource<int>(TaskCreationOptions.RunContinuationsAsynchronously);
        using var app =
            new TestedApp(
                new Log(
                    new ProviderTarget(() =>
                        new GivenLoggerProvider(new MessageNotingLogger(messages))
                    )
                ),
                new AsIngredient(Place.ErrorCompression, app => app.Use(async (request, next) =>
                {
                    await next(request);
                    end.SetResult(request.Response.StatusCode);
                })),
                new TestLogin("ada", "admin"),
                new Roles(async (_, cancel) =>
                {
                    await cancellation.CancelAsync();
                    await Task.Delay(5_000, cancel);
                    return ["admin"];
                }),
                new Routes(
                    new Open(
                        new RoleAccess("admin"),
                        new Get("/settings", () => answers.Enqueue("dark"))
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        await Record.ExceptionAsync(() => client.GetAsync("/settings", cancellation.Token));

        Assert.Equal(
            (StatusCodes.Status499ClientClosedRequest, 0, 0),
            (
                await end.Task.WaitAsync(
                    TimeSpan.FromSeconds(10)
                ),
                answers.Count,
                messages.Count(message => message.StartsWith("Error") || message.StartsWith("Critical"))
            )
        );
    }

    [Fact]
    public async Task RefuseSecondSource()
    {
        using var app =
            new TestedApp(
                new Roles(_ => ["admin"]),
                new Roles(_ => ["editor"])
            );

        Assert.Contains(
            "one ingredient for the roles of users",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }
}
