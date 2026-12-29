using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of a redirect to HTTPS.
/// </summary>
public static class HttpsSmarts
{
    /// <summary>
    /// Redirect whose browsers stay with HTTPS for the span of time.
    /// </summary>
    // A span of zero lets them go back to HTTP.
    public static Https For(this Https https, TimeSpan span) =>
        new Https(https, new HstsMaxAge(span));

    /// <summary>
    /// Redirect whose browsers stay with HTTPS on each subdomain too.
    /// </summary>
    // A subdomain without HTTPS can no longer be reached by such a browser.
    public static Https WithSubdomains(this Https https) =>
        new Https(https, new Subdomains());
}
