namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that keep the cookie of a login from other websites.
/// </summary>
public static class WithoutCookiesSmarts
{
    /// <summary>
    /// Allowed origins whose pages call without the cookie of a login.
    /// </summary>
    public static IIngredient WithoutCookies(this IIngredient allowedOrigins) => new WithoutCookies(allowedOrigins);
}
