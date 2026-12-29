namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that take the cookie of a login out of calls from other websites.
/// </summary>
public static class WithoutCookiesSmarts
{
    /// <summary>
    /// Allowed origins whose pages call without the cookie of a login.
    /// </summary>
    public static IIngredient WithoutCookies(this IIngredient allowedOrigins) => new WithoutCookies(allowedOrigins);
}
