using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of allowed origins.
/// </summary>
public static class AllowedOriginsSmarts
{
    /// <summary>
    /// Allowed origins whose pages call without the cookie of a login.
    /// </summary>
    public static AllowedOrigins WithoutCookies(this AllowedOrigins origins) =>
        new AllowedOrigins(origins, new NoCookies());
}
