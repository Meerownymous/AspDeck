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
    // A caller without a login has no claims.
    Task<bool> Allows(ClaimsPrincipal caller, CancellationToken cancel = default);

    /// <summary>
    /// Whether it allows only callers with a login.
    /// </summary>
    bool NeedsLogin();

    /// <summary>
    /// Whether it asks for a role of the caller.
    /// </summary>
    bool NeedsRole();
}
