using System.Security.Claims;

namespace AspDeck;

/// <summary>
/// Rule that says who may use a route.
/// </summary>
public interface IAccess
{
    /// <summary>
    /// Whether this caller may use the route.
    /// </summary>
    // A caller who isn't logged in has no claims.
    Task<bool> Allows(ClaimsPrincipal caller, CancellationToken cancel = default);

    /// <summary>
    /// Whether the caller needs a login.
    /// </summary>
    bool NeedsLogin();

    /// <summary>
    /// Whether the caller needs a role.
    /// </summary>
    bool NeedsRole();
}
