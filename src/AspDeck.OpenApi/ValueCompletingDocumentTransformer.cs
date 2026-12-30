using System.Text.RegularExpressions;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AspDeck.OpenApi;

/// <summary>
/// Change that lists every value in a path, even if the route's function doesn't take it.
/// </summary>
public sealed class ValueCompletingDocumentTransformer : IOpenApiDocumentTransformer
{
    public Task TransformAsync(
        OpenApiDocument document,
        OpenApiDocumentTransformerContext context,
        CancellationToken cancel
    )
    {
        foreach (var (path, _, operation) in new DescribedOperations(document))
        {
            var parameters =
                new[] { operation.Parameters }
                    .OfType<IList<IOpenApiParameter>>()
                    .SelectMany(values => values)
                    .ToList();
            parameters.AddRange(
                Regex
                    .Matches(path, "{([^}]*)}")
                    .Select(value => value.Groups[1].Value)
                    .Except(
                        parameters
                            .Where(parameter => parameter.In == ParameterLocation.Path)
                            .Select(parameter => $"{parameter.Name}")
                    ).Select(name =>
                        new OpenApiParameter
                        {
                            Name = name,
                            In = ParameterLocation.Path,
                            Required = true,
                            Schema = new OpenApiSchema { Type = JsonSchemaType.String }
                        }
                    ).ToArray()
            );
            if (parameters.Count > 0)
                operation.Parameters = parameters;
        }
        return Task.CompletedTask;
    }
}
