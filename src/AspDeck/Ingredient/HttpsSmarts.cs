using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of a redirect to HTTPS.
/// </summary>
public static class HttpsSmarts
{
    /// <summary>
    /// Redirect that tells browsers to stay with HTTPS for the given time.
    /// </summary>
    // A time of zero lets them go back to HTTP.
    public static Https For(this Https https, TimeSpan span) =>
        new Https(https, new HstsMaxAge(span));

    /// <summary>
    /// Redirect that tells browsers to stay with HTTPS on every subdomain too.
    /// </summary>
    // Such a browser can no longer reach a subdomain without HTTPS.
    public static Https WithSubdomains(this Https https) =>
        new Https(https, new Subdomains());
}
