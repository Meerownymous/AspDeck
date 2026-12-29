using System.Text.Json;
using Tonga.Enumerable;

namespace AspDeck.Tests.OpenApi;

/// <summary>
/// Paths of a description.
/// </summary>
public sealed class DescribedPaths(string description) : EnumerableEnvelope<string>(
    () =>
        JsonDocument
            .Parse(description)
            .RootElement
            .GetProperty("paths")
            .EnumerateObject()
            .Select(path => path.Name)
);
