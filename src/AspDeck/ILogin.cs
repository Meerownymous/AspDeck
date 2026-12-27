using System.Security.Claims;

namespace AspDeck;

/// <summary>
/// Way for a caller to show who they are.
/// </summary>
public interface ILogin
{
    /// <summary>
    /// What this login adds to an app.
    /// </summary>
    IIngredient Ingredient();

    /// <summary>
    /// Names of this login in ASP.NET.
    /// </summary>
    // The last one decides how the app answers a caller without a login.
    string[] Schemes();

    /// <summary>
    /// Whether this caller came in by this login.
    /// </summary>
    bool Knows(ClaimsPrincipal caller);
}
