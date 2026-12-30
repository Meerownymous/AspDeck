using System.Security.Claims;

namespace AspDeck;

/// <summary>
/// Way for a caller to show who they are.
/// </summary>
public interface ILogin
{
    /// <summary>
    /// What this login adds to the routes of an app.
    /// </summary>
    // A sign-in has to name its scheme, and a provider has to name it as its SignInScheme, because no login of a Closed is
    // a default.
    IRoute Route();

    /// <summary>
    /// Names of this login in ASP.NET.
    /// </summary>
    // The last one decides how the app answers a caller who isn't logged in.
    string[] Schemes();

    /// <summary>
    /// Whether this caller used this login.
    /// </summary>
    // The caller may have only one of the several identities of a request.
    bool Knows(ClaimsPrincipal caller);
}
