using AspDeck.Access;
using AspDeck.Host;
using AspDeck.OpenApi;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Access;
using AspDeck.Tests.Login;
using AspDeck.Tests.Route;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// App that treats each caller as an editor and has a description for each kind of reader.
/// </summary>
public sealed class SeveralReadersApp(ILogin login) : HostEnvelope(
    () =>
        new TestedApp(
            new Routes(
                new OpenApiRoute(),
                new Get("/tea", () => "Green tea"),
                new Closed(
                    login,
                    new UnmarkedGroup("/shop", new OpenApiRoute()),
                    new Get("/orders", () => new Order(Guid.Empty)),
                    new Get("/ordered", [Authorize] () => "Green tea"),
                    new Open(
                        new RoleAccess("editor"),
                        new UnmarkedGroup("/editors", new OpenApiRoute()),
                        new Get("/articles", () => "Green tea")
                    ),
                    new Open(
                        new EveryoneAccess(),
                        new UnmarkedGroup("/guests", new OpenApiRoute()),
                        new Get("/help", () => "Green tea")
                    )
                ),
                new Closed(
                    login,
                    new UnmarkedGroup("/staff", new OpenApiRoute()),
                    new RouteGroup(
                        "/staff",
                        new Get("/wages", () => new Price("EUR", 1, 1))
                    ),
                    new Get("/plans", () => "Green tea")
                        .Described()
                ),
                new RouteGroup(
                    "/box",
                    new Closed(login, new OpenApiRoute(), new Get("/inner", () => "Green tea")),
                    new Get("/outer", () => "Green tea")
                ),
                new Open(new RefusingAccess(), new Get("/secret", () => "Green tea")),
                new AsRoute(
                    _ => { },
                    endpoints =>
                    {
                        endpoints.MapGet("/plain", () => "Green tea");
                        endpoints
                            .MapGet("/ruled", () => "Green tea")
                            .RequireAuthorization();
                        endpoints
                            .MapGet("/policed", () => "Green tea")
                            .WithMetadata(
                                new AuthorizationPolicyBuilder()
                                    .RequireAuthenticatedUser()
                                    .Build()
                            );
                    }
                )
            ),
            new TestLogin("ada", "editor")
        )
)
{
    /// <summary>
    /// App that uses the same login for all its closed routes.
    /// </summary>
    public SeveralReadersApp() : this(new ShopTokenLogin())
    { }
}
