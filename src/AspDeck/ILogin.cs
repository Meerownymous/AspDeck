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
    // A sign-in names its scheme, also as the SignInScheme of a provider, for no login of a Closed is a default.
    IRoute Route();

    /// <summary>
    /// Names of this login in ASP.NET.
    /// </summary>
    // The last one decides how the app answers a caller without a login.
    string[] Schemes();

    /// <summary>
    /// Whether this caller came in by this login.
    /// </summary>
    // A caller with several logins is also asked about one identity at a time.
    bool Knows(ClaimsPrincipal caller);
}
