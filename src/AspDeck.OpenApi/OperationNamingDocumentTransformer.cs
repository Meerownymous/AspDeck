using System.Text.RegularExpressions;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AspDeck.OpenApi;

/// <summary>
/// Change that names each route after its method and path: getOrdersById for GET /orders/{id}.
/// </summary>
// A route with an [EndpointName] keeps that name. If a name comes up twice, the second one gets a number: getOrdersById2.
public sealed class OperationNamingDocumentTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancel
    )
    {
        var described =
            new DescribedOperations(document)
                .OrderBy(route => string.IsNullOrEmpty(route.Operation.OperationId))
                .ToArray();
        foreach (
            var (operation, name) in
            described
                .Select(route => route.Operation)
                .Zip(
                    new UniqueNames(
                        described.Select(route =>
                            string.IsNullOrEmpty(route.Operation.OperationId)
                                ? Name(route.Method, route.Path)
                                : route.Operation.OperationId
                        )
                    )
                ).ToArray()
        )
            operation.OperationId = name;
        return Task.CompletedTask;
    }

    private static string Name(HttpMethod method, string path) =>
        method.Method.ToLowerInvariant()
        + string.Concat(
            new Regex("[A-Za-z0-9]+")
                .Matches(
                    path.Replace("{", "/by/")
                ).Select(word => $"{char.ToUpperInvariant(word.Value[0])}{word.Value[1..]}")
        );
}
