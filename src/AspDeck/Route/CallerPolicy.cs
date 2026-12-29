using Microsoft.AspNetCore.Authorization;

namespace AspDeck.Route;

/// <summary>
/// Policy that a <see cref="CallerEndpointCheck"/> added to a route.
/// </summary>
public sealed record CallerPolicy(AuthorizationPolicy Policy);
