using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of a limit of requests.
/// </summary>
public static class RequestLimitSmarts
{
    /// <summary>
    /// Limit whose users with a valid login pass even if their IP address has used it up.
    /// </summary>
    // Someone at that address may try twice as many passwords in a span.
    public static RequestLimit UsersBypassAddressLimit(this RequestLimit limit) =>
        new RequestLimit(limit, new AddressLimitBypass());
}
