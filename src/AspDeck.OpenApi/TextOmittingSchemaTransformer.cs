using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;

namespace AspDeck.OpenApi;

/// <summary>
/// Change that describes a number only as a number.
/// </summary>
public sealed class TextOmittingSchemaTransformer : IOpenApiSchemaTransformer
{
    public Task TransformAsync(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken cancel
    )
    {
        if (
            schema.Type is { } kinds
            && (kinds & (JsonSchemaType.Integer | JsonSchemaType.Number)) != 0
            && IsWrittenAsText(context) is false
        )
        {
            schema.Type = kinds & ~JsonSchemaType.String;
            schema.Pattern = default;
        }
        return Task.CompletedTask;
    }

    private static bool IsWrittenAsText(OpenApiSchemaTransformerContext context) =>
        new[] { context.JsonPropertyInfo }
            .OfType<JsonPropertyInfo>()
            .Select(property => property.NumberHandling)
            .Append(context.JsonTypeInfo.NumberHandling)
            .Append(context.JsonTypeInfo.Options.NumberHandling)
            .OfType<JsonNumberHandling>()
            .First()
            .HasFlag(JsonNumberHandling.WriteAsString);
}
