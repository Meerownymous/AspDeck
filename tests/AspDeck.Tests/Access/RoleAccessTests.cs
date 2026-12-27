using System.Net;
using AspDeck.Access;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using Xunit;

namespace AspDeck.Tests.Access;

public sealed class RoleAccessTests
{
    [Theory]
    [InlineData("editor", HttpStatusCode.OK)]
    [InlineData("admin", HttpStatusCode.OK)]
    [InlineData("reader", HttpStatusCode.Forbidden)]
    public async Task AllowsUserWithOneOfRoles(string role, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new TestedApp(
                    new TestLogin("ada", role),
                    new Routes(
                        new Open(
                            new RoleAccess("editor", "admin"),
                            new Get("/articles", () => "Green tea")
                        )
                    )
                ).Answer("/articles")
            ).Status
        );

    [Fact]
    public async Task ForbidsUserWithoutRole() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Forbidden, ""),
            await new TestedApp(
                new TestLogin("ada"),
                new Routes(
                    new Open(
                        new RoleAccess("admin"),
                        new Get("/settings", () => "dark")
                    )
                )
            ).Answer("/settings")
        );

    [Fact]
    public async Task AsksCallerWithoutLoginForOne() =>
        Assert.Equal(
            new Answer(HttpStatusCode.Unauthorized, ""),
            await new BasicAuthApp(
                "green tea",
                new Routes(
                    new Open(
                        new RoleAccess("admin"),
                        new Get("/settings", () => "dark")
                    )
                )
            ).Answer("/settings")
        );

    [Theory]
    [InlineData(HttpStatusCode.Forbidden, "editor")]
    [InlineData(HttpStatusCode.Forbidden, "admin")]
    [InlineData(HttpStatusCode.OK, "editor", "admin")]
    public async Task NeedsRoleOfEachOpen(HttpStatusCode status, params string[] roles) =>
        Assert.Equal(
            status,
            (
                await new TestedApp(
                    new TestLogin("ada", roles),
                    new Routes(
                        new Open(
                            new RoleAccess("editor"),
                            new RouteGroup(
                                "/articles",
                                new Open(
                                    new RoleAccess("admin"),
                                    new Get("/drafts", () => "Green tea")
                                )
                            )
                        )
                    )
                ).Answer("/articles/drafts")
            ).Status
        );
}
