using AspDeck.Feature;
using Microsoft.AspNetCore.OpenApi;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Feature that describes the routes below one path alone.
/// </summary>
public sealed class PathChoosingFeature(string path) : FeatureEnvelope<OpenApiOptions>((options, _) =>
    options.ShouldInclude = route => $"{route.RelativePath}".StartsWith(path, StringComparison.Ordinal)
);
