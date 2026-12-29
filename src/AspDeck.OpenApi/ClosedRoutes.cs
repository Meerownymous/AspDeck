using AspDeck.Feature;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.OpenApi;

/// <summary>
/// Feature that describes each closed route in development.
/// </summary>
public sealed class ClosedRoutes() : FeatureEnvelope<EndpointBuilder>((endpoint, _) =>
    endpoint.Metadata.Add(new ReaderRule(SeesClosedRoutes: true))
);
