using System.Collections;
using System.Reflection;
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
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        foreach (
            var resolver in
                new[] { options.TypeInfoResolver }
                    .OfType<IJsonTypeInfoResolver>()
        )
            options.TypeInfoResolver = 
                resolver
                    .WithAddedModifier(RequireStructValues)
                    .WithAddedModifier(RefuseNullItems);
    }

    private static void RefuseNullItems(JsonTypeInfo shape)
    {
        if (shape.Options.RespectNullableAnnotations && shape.Properties.Any(MayBeList))
        {
            var checks = new Lazy<Func<object, bool>[]>(() => RecordChecks(shape));
            shape.OnDeserialized +=
                record =>
                {
                    if (checks.Value.Any(holdsNull => holdsNull(record)))
                        throw new JsonException("A list or dictionary holds a null that its declaration doesn't allow.");
                };
        }
    }

    private static Func<object, bool>[] RecordChecks(JsonTypeInfo shape) =>
        new FilledProperties(shape)
            .Where(MayBeList)
            .SelectMany(property =>
                new[] { property.Get }
                    .OfType<Func<object, object?>>()
                    .SelectMany(recordAsValue =>
                        PropertyChecks(
                            property,
                            record =>
                                new[] { recordAsValue(record) }
                                    .OfType<object>()
                        )
                    )
            ).ToArray();

    private static IEnumerable<Func<object, bool>> PropertyChecks(
        JsonPropertyInfo property,
        Func<object, IEnumerable<object>> recordAsLists
    )
    {
        foreach (
            var holdNull in
            new NullItemChecks(
                property.Options.GetTypeInfo(property.PropertyType),
                new PropertyNullability(property)
            )
        )
            yield return
                record =>
                    holdNull(recordAsLists(record));
    }

    private static bool MayBeList(JsonPropertyInfo property) =>
        property.PropertyType != typeof(string)
        && property.PropertyType.IsAssignableTo(typeof(IEnumerable))
        && new NullFallback<JsonConverter, bool>(
            property.CustomConverter,
            _ => false,
            () => true
        ).Value();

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
