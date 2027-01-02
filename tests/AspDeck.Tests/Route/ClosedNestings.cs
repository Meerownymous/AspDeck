using Tonga.Enumerable;

namespace AspDeck.Tests.Route;

/// <summary>
/// Names of the blocks around a route, for every way to nest one Closed in up to the given number of other blocks.
/// </summary>
public sealed class ClosedNestings(int depth) : EnumerableEnvelope<string[]>(
    () =>
        from count in Enumerable.Range(0, depth + 1)
        from others in new AllSequences<string>(
            count,
            "RouteGroup", "OpenForEveryone", "OpenForAdmin", "Uncompressed", "Limited", "Intercepted",
            "Intercepted by a filter", "Unlimited", "Unredirected"
        )
        from place in Enumerable.Range(0, count + 1)
        from route in new[] { "Get", "Get [Authorize]", "Get [Role]", "Get [Policy]", "Get [Cookies]" }
        select (string[])[.. others[..place], "Closed", .. others[place..], route]
);
