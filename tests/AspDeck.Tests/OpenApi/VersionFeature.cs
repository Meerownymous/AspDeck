using AspDeck.Feature;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Feature that writes a description in OpenAPI 3.0 or 3.1.
/// </summary>
public sealed class VersionFeature(string version) : FeatureEnvelope<OpenApiOptions>((options, _) =>
    options.OpenApiVersion = Enum.Parse<OpenApiSpecVersion>($"OpenApi{version.Replace('.', '_')}")
);
