namespace AspDeck.Route;

/// <summary>
/// Routes whose answers stay uncompressed.
/// </summary>
public sealed class Uncompressed(params IRoute[] routes) : RouteEnvelope(
    new MarkedRoute(new CompressionRule(AllowsCompression: false), routes)
);
