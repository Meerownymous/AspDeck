using System.Security.Claims;
using AspDeck.Route;

namespace AspDeck.Tests.Route;

/// <summary>
/// Route that answers a GET request to /claims with the claims of its user.
/// </summary>
public sealed class ClaimsRoute() : RouteEnvelope(
    new Get(
        "/claims",
        (ClaimsPrincipal user) => user.Claims.Select(claim => claim.Value)
    )
);
