using AspDeck.Login;
using AspDeck.Route;
using AspDeck.Setting;
using AspDeck.Tests.Route;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Nestings of routes for one client, in three groups: own, shared and none.
/// </summary>
// Each group says which Closed is around a nesting. A nesting stands below its index, such as /ada/own/0.
public sealed class ClientNestingsRoute(string client, string[][] nestings, ILogin login) : RouteEnvelope(
    new UnmarkedGroup(
        $"/{client}",
        new UnmarkedGroup(
            "/own",
            NestedRoutes(nestings, login)
        ),
        new Closed(
            login,
            new UnmarkedGroup(
                "/shared",
                NestedRoutes(
                    WithoutClosed(nestings),
                    login
                )
            )
        ),
        new UnmarkedGroup(
            "/none",
            NestedRoutes(
                WithoutClosed(nestings),
                login
            )
        )
    )
)
{
    /// <summary>
    /// Nestings for a client with the secret "tea".
    /// </summary>
    public ClientNestingsRoute(string client, string[][] nestings) : this(
        client,
        nestings,
        new BasicAuthLogin(new GivenSettings(("ClientId", client), ("Secret", "tea")))
    )
    { }

    private static IRoute[] NestedRoutes(string[][] nestings, ILogin login) =>
        nestings
            .Select(IRoute (blocks, index) => new UnmarkedGroup($"/{index}", new NestedRoute(blocks, login)))
            .ToArray();

    private static string[][] WithoutClosed(string[][] nestings) =>
        nestings
            .Select(blocks =>
                blocks
                    .Where(block => block != "Closed")
                    .ToArray()
            ).DistinctBy(blocks => string.Join(" ", blocks))
            .ToArray();
}
