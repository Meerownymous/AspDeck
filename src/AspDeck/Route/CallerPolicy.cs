using Microsoft.AspNetCore.Authorization;

namespace AspDeck.Route;

/// <summary>
/// Policy that checks the login or the access around a route.
/// </summary>
public sealed record CallerPolicy(AuthorizationPolicy Policy);
