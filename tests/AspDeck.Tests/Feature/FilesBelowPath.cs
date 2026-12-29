using AspDeck.Feature;
using Microsoft.AspNetCore.Builder;

namespace AspDeck.Tests.Feature;

/// <summary>
/// Feature that serves files below a path.
/// </summary>
public sealed class FilesBelowPath(string path) : FeatureEnvelope<StaticFileOptions>((options, _) =>
    options.RequestPath = path
);
