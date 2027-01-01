using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Http.Json;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Microsoft.OpenApi;

namespace AspDeck.OpenApi;

/// <summary>
/// Change that lists the C# names of an enum in a path, a query or a header.
/// </summary>
// ASP.NET lists the names of the JSON here, but only reads the ones in C#. An enum with the same names in both keeps
// its description.
public sealed class EnumNamingOperationTransformer : IOpenApiOperationTransformer
{
    public Task TransformAsync(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken cancel
    )
    {
        var options =
            context.ApplicationServices
                .GetRequiredService<IOptions<JsonOptions>>()
                .Value.SerializerOptions;
        foreach (
            var (parameter, value) in
            new[] { operation.Parameters }
                .OfType<IList<IOpenApiParameter>>()
                .SelectMany(parameters => parameters)
                .OfType<OpenApiParameter>()
                .Join(
                    context.Description.ParameterDescriptions,
                    parameter => (parameter.Name, $"{parameter.In}"),
                    value => (value.Name, value.Source.Id),
                    (parameter, value) => (parameter, value)
                )
        )
        {
            var single = NotNullable(value.Type);
            var item = Item(single);
            if (IsRenamed(single, options))
                parameter.Schema = DefaultingSchema(single, $"{value.DefaultValue}");
            else if (IsRenamed(item, options))
                parameter.Schema =
                    new OpenApiSchema
                    {
                        Type = JsonSchemaType.Array,
                        Items = NamesSchema(item)
                    };
        }
        return Task.CompletedTask;
    }

    private static bool IsRenamed(Type value, JsonSerializerOptions options) =>
        value.IsEnum
        && Enum
            .GetNames(value)
            .Any(name =>
                JsonSerializer.Serialize(
                    Enum.Parse(value, name),
                    value,
                    options
                ) != $"\"{name}\""
            );

    private static Type NotNullable(Type value) =>
        new[] { Nullable.GetUnderlyingType(value), value }
            .OfType<Type>()
            .First();

    private static Type Item(Type list) =>
        new[] { list.GetElementType(), list }
            .OfType<Type>()
            .First();

    private static OpenApiSchema NamesSchema(Type value) =>
        new()
        {
            Type = JsonSchemaType.String,
            Enum =
                Enum
                    .GetNames(value)
                    .Select(name => JsonValue.Create(name))
                    .ToList<JsonNode>()
        };

    private static OpenApiSchema DefaultingSchema(Type value, string fallback)
    {
        var schema = NamesSchema(value);
        if (
            Enum
                .GetNames(value)
                .Contains(fallback)
        )
            schema.Default = JsonValue.Create(fallback);
        return schema;
    }
}
