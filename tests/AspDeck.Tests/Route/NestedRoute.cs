using AspDeck.Access;
using AspDeck.OpenApi;
using AspDeck.Route;
using Microsoft.AspNetCore.Authorization;

namespace AspDeck.Tests.Route;

/// <summary>
/// Route inside the given blocks, with the first one on the outside.
/// </summary>
public sealed class NestedRoute(string[] blocks, int requests, ILogin login) : RouteEnvelope(
    blocks[0] switch
    {
        "Closed" => new Closed(login, new NestedRoute(blocks[1..], requests, login)),
        "RouteGroup" => new RouteGroup("/group", new NestedRoute(blocks[1..], requests, login)),
        "OpenForEveryone" => new Open(new EveryoneAccess(), new NestedRoute(blocks[1..], requests, login)),
        "OpenForAdmin" => new Open(new RoleAccess("admin"), new NestedRoute(blocks[1..], requests, login)),
        "Uncompressed" => new Uncompressed(new NestedRoute(blocks[1..], requests, login)),
        "Unlimited" => new Unlimited(new NestedRoute(blocks[1..], requests, login)),
        "Unredirected" => new Unredirected(new NestedRoute(blocks[1..], requests, login)),
        "Intercepted" =>
            new Intercepted(
                (context, next) => next(context),
                new NestedRoute(blocks[1..], requests, login)
            ),
        "Intercepted by a filter" =>
            new Intercepted(
                new CallNotingFilter("filter", []),
                new NestedRoute(blocks[1..], requests, login)
            ),
        "Described" => new Described(new NestedRoute(blocks[1..], requests, login)),
        "Limited" =>
            new Limited(
                requests,
                TimeSpan.FromMinutes(1),
                new NestedRoute(blocks[1..], requests, login)
            ),
        "Get, OpenApiRoute" => new JoinedRoute(new Get("", () => "Green tea"), new OpenApiRoute()),
        "Get" => new Get("", () => "Green tea"),
        "Get [Authorize]" => new Get("", [Authorize] () => "Green tea"),
        "Get [Role]" => new Get("", [Authorize(Roles = "admin")] () => "Green tea"),
        "Get [Policy]" => new Get("", [Authorize(Policy = "any")] () => "Green tea"),
        "Get [Cookies]" => new Get("", [Authorize(AuthenticationSchemes = "Cookies")] () => "Green tea"),
        _ => throw new ArgumentException($"{blocks[0]} is no block of this route.", nameof(blocks))
    }
)
{
    /// <summary>
    /// Route whose limits are never reached.
    /// </summary>
    public NestedRoute(string[] blocks, ILogin login) : this(blocks, int.MaxValue, login)
    { }
}
