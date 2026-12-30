using AspDeck.Feature;

namespace AspDeck.Ingredient;

/// <summary>
/// Smarts that set an option of a request limit.
/// </summary>
public static class RequestLimitSmarts
{
    /// <summary>
    /// Limit that lets users with a valid login pass even if their IP address has used it up.
    /// </summary>
    // Someone at that address can then try twice as many passwords per time span.
    public static RequestLimit UsersBypassAddressLimit(this RequestLimit limit) =>
        new RequestLimit(limit, new AddressLimitBypass());
}
