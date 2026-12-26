using System.Security.Claims;

namespace AspDeck;

/// <summary>
/// Rule that says who may use a route.
/// </summary>
public interface IAccess
{
    /// <summary>
    /// Whether this person may use the route.
    /// </summary>
    // A person without a login has no claims.
    Task<bool> Allows(ClaimsPrincipal person);
}
