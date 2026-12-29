using Microsoft.AspNetCore.Authorization;

namespace AspDeck.Route;

/// <summary>
/// Policy that asks the login or the access around a route.
/// </summary>
public sealed record CallerPolicy(AuthorizationPolicy Policy);
