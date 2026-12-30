using AspDeck.Feature;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.OpenApi;

/// <summary>
/// Feature that adds every closed route to a description in development.
/// </summary>
public sealed class ShownClosedRoutes() : FeatureEnvelope<EndpointBuilder>((endpoint, _) =>
    endpoint.Metadata.Add(new ReaderRule(SeesClosedRoutes: true))
);
