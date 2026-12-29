using Microsoft.AspNetCore.Builder;

namespace AspDeck.Route;

/// <summary>
/// Routes whose answers stay uncompressed.
/// </summary>
public sealed class Uncompressed(params IRoute[] routes) : RouteEnvelope(
    new JoinedRoute(routes).Configure,
    endpoints =>
        new JoinedRoute(routes)
            .Map(
                endpoints
                    .MapGroup("")
                    .WithMetadata(new CompressionRule(AllowsCompression: false))
            )
);
