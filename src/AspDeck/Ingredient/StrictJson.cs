using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using AspDeck.Null;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;

namespace AspDeck.Ingredient;

/// <summary>
/// Ingredient that answers 400 to JSON with a missing or unreadable value, and names that value.
/// </summary>
public sealed class StrictJson() : IngredientEnvelope(
    new JoinedIngredient(
        new AsIngredient(builder =>
            builder.Services
                .ConfigureHttpJsonOptions(options => Tighten(options.SerializerOptions))
                .Configure<RouteHandlerOptions>(options => options.ThrowOnBadRequest = false)
        ),
        new RefusedValuesReport()
    )
)
{
    private static void Tighten(JsonSerializerOptions options)
    {
        options.RespectNullableAnnotations = true;
        options.RespectRequiredConstructorParameters = true;
        options.Converters.Add(new SingleNameEnums(options, new JsonStringEnumConverter(allowIntegerValues: false)));
        foreach (var resolver in Resolvers(options))
            options.TypeInfoResolver =
                resolver
                    .WithAddedModifier(RequireStructValues)
                    .WithAddedModifier(RefuseUnsetProperties)
                    .WithAddedModifier(RefuseIncompleteLists);
    }

    private static IEnumerable<IJsonTypeInfoResolver> Resolvers(JsonSerializerOptions options) =>
        new[] { options.TypeInfoResolver }
            .OfType<IJsonTypeInfoResolver>();

    private static void RefuseUnsetProperties(JsonTypeInfo shape)
    {
        if (shape.Kind == JsonTypeInfoKind.Object && shape.Options.RespectNullableAnnotations)
        {
            var nullFree = new Lazy<JsonPropertyInfo[]>(() => NullFreeProperties(shape));
            shape.OnDeserialized +=
                record =>
                {
                    if (nullFree.Value.Any(property => IsNull(property, record)))
                        throw UnsetRefusal(nullFree.Value.Where(property => IsNull(property, record)));
                };
        }
    }

    private static JsonException UnsetRefusal(IEnumerable<JsonPropertyInfo> unset)
    {
        var refusal = new JsonException("A property has no value.");
        foreach (var property in unset)
            refusal.Data[property.Name] = "The value is missing.";
        return refusal;
    }

    private static JsonPropertyInfo[] NullFreeProperties(JsonTypeInfo shape) =>
        new JsonFilledProperties(shape)
            .Where(property => property.IsSetNullable is false && IsSetByConstructor(property) is false)
            .ToArray();

    private static bool IsSetByConstructor(JsonPropertyInfo property) =>
        new NullFallback<JsonParameterInfo, bool>(
            property.AssociatedParameter,
            _ => true,
            () => false
        ).Value();

    private static bool IsNull(JsonPropertyInfo property, object record) =>
        property.Get is { } value && value(record) is not { };

    private static void RefuseIncompleteLists(JsonTypeInfo shape)
    {
        if (shape.Kind == JsonTypeInfoKind.Object && shape.Options.RespectNullableAnnotations)
        {
            var nullFreeLists = new Lazy<(JsonPropertyInfo List, int[] Depths)[]>(() => NullFreeLists(shape));
            shape.OnDeserialized +=
                record =>
                {
                    if (MissesValue(record, nullFreeLists.Value))
                        throw new JsonException("A list has a null where a value has to be.");
                };
        }
    }

    private static (JsonPropertyInfo List, int[] Depths)[] NullFreeLists(JsonTypeInfo shape) =>
        new JsonFilledProperties(shape)
            .Where(property =>
                new NullFallback<JsonConverter, bool>(
                    property.CustomConverter,
                    _ => false,
                    () => true
                ).Value()
            ).Select(property =>
                (
                    List: property,
                    Depths:
                        new NullFreeDepths(property)
                            .ToArray()
                )
            ).Where(list => list.Depths.Length > 0)
            .ToArray();

    private static bool MissesValue(
        object record,
        IEnumerable<(JsonPropertyInfo List, int[] Depths)> nullFreeLists
    ) =>
        nullFreeLists.Any(nullFree =>
            Values(nullFree.List, record)
                .SelectMany(list => new IncompleteLists(list, nullFree.Depths))
                .Any()
        );

    private static IEnumerable<object> Values(JsonPropertyInfo property, object record) =>
        property.Get is { } recordAsValue
            ? new[] { recordAsValue(record) }
                .OfType<object>()
                .Where(value => IsUnset(value, property.PropertyType) is false)
            : [];

    private static bool IsUnset(object value, Type declared) =>
        declared.IsValueType && value.Equals(RuntimeHelpers.GetUninitializedObject(declared));

    private static void RequireStructValues(JsonTypeInfo shape)
    {
        var demanded =
            shape.Type.IsValueType && shape.Options.RespectRequiredConstructorParameters
                ? RequiredMembers(shape.Type)
                : [];
        foreach (var property in shape.Properties.Where(CanBeRequired))
            if (demanded.Any(member => member.Equals(property.AttributeProvider)))
                property.IsRequired = true;
    }

    private static bool CanBeRequired(JsonPropertyInfo property) =>
        new NullFallback<Action<object, object?>, bool>(
            property.Set,
            _ => property.IsExtensionData is false,
            () => false
        ).Value();

    private static ICustomAttributeProvider[] RequiredMembers(Type given)
    {
        var constructors = given.GetConstructors();
        return
            constructors.Length == 1
                ? constructors[0]
                    .GetParameters()
                    .Where(parameter => parameter.IsOptional is false)
                    .SelectMany(parameter =>
                        given.GetProperties()
                            .Where(property => property.Name == parameter.Name)
                    ).ToArray<ICustomAttributeProvider>()
                : [];
    }
}
