using System.Collections;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Routing.Patterns;

namespace AspDeck.Route;

/// <summary>
/// Paths of routes for GET that a file answers too, each with that file.
/// </summary>
// A path with a parameter is left out.
public sealed class FileHiddenRoutes(
    IEnumerable<Endpoint> routes,
    Func<string, bool> isServed
) : IEnumerable<(string Path, string File)>
{
    public IEnumerator<(string Path, string File)> GetEnumerator() =>
        routes
            .OfType<RouteEndpoint>()
            .Where(route => route.RoutePattern.Parameters.Count == 0 && AnswersGet(route))
            .Select(route => FixedPath(route.RoutePattern))
            .SelectMany(Files)
            .Where(hidden => isServed(hidden.File))
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static bool AnswersGet(RouteEndpoint route) =>
        route.Metadata
            .OfType<IHttpMethodMetadata>()
            .All(metadata => metadata.HttpMethods.Count == 0 || metadata.HttpMethods.Any(HttpMethods.IsGet));

    private static string FixedPath(RoutePattern pattern) =>
        string.Concat(
            pattern.PathSegments
                .Select(segment =>
                    $"/{string.Concat(segment.Parts.OfType<RoutePatternLiteralPart>().Select(part => part.Content))}"
                )
        );

    private static IEnumerable<(string Path, string File)> Files(string path) =>
        new[] { path, $"{path}/index.html" }
            .Where(file => file.Length > 0)
            .Select(file => (path.Length > 0 ? path : "/", file));
}
