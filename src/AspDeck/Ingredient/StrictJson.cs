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
            options.TypeInfoResolver = resolver.WithAddedModifier(RequireStructValues);
    }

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
