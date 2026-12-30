using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ApiExplorer;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace AspDeck.OpenApi;

/// <summary>
/// Change that describes /orders/{id} and /orders/{number} as one path.
/// </summary>
// The values get their names from the first path. If several of these routes have the same method, it keeps one of them,
// and the log names them all.
public sealed class PathJoiningDocumentTransformer : IOpenApiDocumentTransformer
{
    private const string VALUE_PATTERN = "{([^}]*)}";

    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancel
    )
    {
        LogEqualRoutes(
            context.DescriptionGroups
                .SelectMany(group => group.Items)
                .Where(
                    context.ApplicationServices
                        .GetRequiredService<IOptionsMonitor<OpenApiOptions>>()
                        .Get(context.DocumentName)
                        .ShouldInclude
                ),
            context.ApplicationServices.GetRequiredService<ILogger<OpenApiRoute>>()
        );
        foreach (var (path, firstPath) in EqualPaths(document))
        {
            foreach (var (method, operation) in Operations(document, path))
            {
                RenameValues(
                    operation,
                    ValueNames(path)
                        .Zip(
                            ValueNames(firstPath)
                        ).ToDictionary(names => names.First, names => names.Second)
                );
                Operations(document, firstPath)
                    .TryAdd(method, operation);
            }
            document.Paths.Remove(path);
        }
        return Task.CompletedTask;
    }

    private static void LogEqualRoutes(IEnumerable<ApiDescription> routes, ILogger log)
    {
        foreach (
            var equalRoutes in
            routes
                .GroupBy(
                    route => $"{route.HttpMethod} /{WithoutNames($"{route.RelativePath}").TrimEnd('/')}",
                    route => $"/{route.RelativePath}"
                ).Where(paths => paths.Count() > 1)
        )
            log.LogWarning(
                "The description has only one of the routes {Paths} for {Route}, for OpenAPI cannot tell them apart.",
                string.Join(", ", equalRoutes),
                equalRoutes.Key
            );
    }

    private static string WithoutNames(string path) => Regex.Replace(path, VALUE_PATTERN, "{}");

    private static (string Path, string FirstPath)[] EqualPaths(OpenApiDocument document) =>
        document.Paths.Keys
            .GroupBy(WithoutNames)
            .SelectMany(paths =>
                paths
                    .Skip(1)
                    .Select(path => (path, paths.First()))
            ).ToArray();

    private static Dictionary<HttpMethod, OpenApiOperation> Operations(OpenApiDocument document, string path) =>
        new[] { document.Paths[path].Operations }
            .OfType<Dictionary<HttpMethod, OpenApiOperation>>()
            .First();

    private static IEnumerable<string> ValueNames(string path) =>
        Regex
            .Matches(path, VALUE_PATTERN)
            .Select(match => match.Groups[1].Value);

    private static void RenameValues(OpenApiOperation operation, Dictionary<string, string> newNames)
    {
        foreach (
            var value in
            new[] { operation.Parameters }
                .OfType<IList<IOpenApiParameter>>()
                .SelectMany(values => values)
                .OfType<OpenApiParameter>()
                .Where(value => value.In == ParameterLocation.Path)
        )
            value.Name = newNames.GetValueOrDefault($"{value.Name}", $"{value.Name}");
    }
}
