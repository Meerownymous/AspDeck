using System.Collections;
using Microsoft.OpenApi;

namespace AspDeck.OpenApi;

/// <summary>
/// Operations in a description, each with its method and path.
/// </summary>
public sealed class DescribedOperations(OpenApiDocument document) :
    IEnumerable<(string Path, HttpMethod Method, OpenApiOperation Operation)>
{
    public IEnumerator<(string Path, HttpMethod Method, OpenApiOperation Operation)> GetEnumerator() =>
        document.Paths
            .SelectMany(
                path =>
                    new[] { path.Value.Operations }
                        .OfType<Dictionary<HttpMethod, OpenApiOperation>>()
                        .SelectMany(operations => operations),
                (path, operation) => (path.Key, operation.Key, operation.Value)
            ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
