namespace AspDeck.Route;

/// <summary>
/// Whether requests over HTTP to a route may be redirected to HTTPS.
/// </summary>
public sealed record RedirectRule(bool AllowsRedirect);
