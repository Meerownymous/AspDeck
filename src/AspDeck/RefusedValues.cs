using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AspDeck.Null;

namespace AspDeck;

/// <summary>
/// Values that are missing in a JSON or cannot be read.
/// </summary>
// A member with a converter or a number handling of its own counts as readable.
public sealed class RefusedValues(JsonElement json, JsonTypeInfo shape) : IEnumerable<RefusedValue>
{
    private const string MISSING = "The value is missing.";
    private const string UNREADABLE = "The value cannot be read.";

    public IEnumerator<RefusedValue> GetEnumerator() =>
        RefusedAt("", json, shape)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<RefusedValue> RefusedAt(string path, JsonElement json, JsonTypeInfo shape) =>
        (shape.Kind, json.ValueKind) switch
        {
            (JsonTypeInfoKind.Object, JsonValueKind.Object) => RefusedMembers(path, json, shape),
            (JsonTypeInfoKind.Enumerable, JsonValueKind.Array) => RefusedElements(path, json, shape),
            (JsonTypeInfoKind.Dictionary, JsonValueKind.Object) => RefusedEntries(path, json, shape),
            _ => CanRead(json, shape) ? [] : [new(path, UNREADABLE)]
        };

    private static IEnumerable<RefusedValue> RefusedMembers(string path, JsonElement json, JsonTypeInfo shape)
    {
        var valuesByName =
            json.EnumerateObject()
                .ToLookup(
                    member => member.Name,
                    member => member.Value,
                    NameComparer(shape.Options)
                );
        foreach (
            var property in
            FilledShape(json, shape)
                .Properties
                .Where(IsFilled)
        )
        {
            var memberPath = MemberPath(path, property.Name);
            if (valuesByName.Contains(property.Name) is false && property.IsRequired)
                yield return new(memberPath, MISSING);
            foreach (var value in valuesByName[property.Name].Where(_ => HasOwnFormat(property, shape) is false))
            {
                var valueShape = shape.Options.GetTypeInfo(property.PropertyType);
                if (value.ValueKind != JsonValueKind.Null)
                    foreach (var refused in RefusedAt(memberPath, value, valueShape))
                        yield return refused;
                else if (RefusesNull(value, property, valueShape))
                    yield return new(memberPath, MISSING);
            }
        }
    }

    private static IEnumerable<RefusedValue> RefusedElements(string path, JsonElement json, JsonTypeInfo shape) =>
        ElementShapes(shape)
            .SelectMany(elementShape =>
                json.EnumerateArray()
                    .SelectMany((element, index) =>
                        RefusedAt($"{path}[{index}]", element, elementShape)
                    )
            );

    private static IEnumerable<RefusedValue> RefusedEntries(string path, JsonElement json, JsonTypeInfo shape) =>
        ElementShapes(shape)
            .SelectMany(elementShape =>
                json.EnumerateObject()
                    .SelectMany(entry =>
                        RefusedAt(
                            MemberPath(path, entry.Name),
                            entry.Value,
                            elementShape
                        )
                    )
            );

    private static string MemberPath(string path, string name) => path.Length == 0 ? name : $"{path}.{name}";

    private static JsonTypeInfo[] ElementShapes(JsonTypeInfo shape) =>
        // System.Text.Json has null here for a collection without a type argument.
        new NullFallback<Type, JsonTypeInfo[]>(
            shape.ElementType,
            element =>
            [
                shape.Options.GetTypeInfo(element)
            ],
            () => []
        ).Value();

    /// <summary>
    /// Shape whose members the JSON fills: the one its discriminator names, or the one inside a Nullable.
    /// </summary>
    private static JsonTypeInfo FilledShape(JsonElement json, JsonTypeInfo shape) =>
        shape.Options.GetTypeInfo(
            // System.Text.Json has null here for a type without derived ones, and .NET for one that is not Nullable.
            new NullFallback<JsonPolymorphismOptions, IEnumerable<Type>>(
                shape.PolymorphismOptions,
                polymorphism => NamedDerived(json, polymorphism),
                () => []
            ).Value()
                .Append(
                    new NullFallback<Type>(
                        Nullable.GetUnderlyingType(shape.Type),
                        () => shape.Type
                    ).Value()
                ).First()
        );

    private static IEnumerable<Type> NamedDerived(JsonElement json, JsonPolymorphismOptions polymorphism) =>
        json.TryGetProperty(polymorphism.TypeDiscriminatorPropertyName, out var discriminator)
            ? polymorphism.DerivedTypes
                .Where(derived => $"{derived.TypeDiscriminator}" == discriminator.ToString())
                .Select(derived => derived.DerivedType)
            : [];

    private static bool CanRead(JsonElement json, JsonTypeInfo shape)
    {
        var readable = true;
        try
        {
            json.Deserialize(shape);
        }
        catch (Exception)
        {
            // A converter of an app may throw any exception.
            readable = false;
        }
        return readable;
    }

    private static StringComparer NameComparer(JsonSerializerOptions options) =>
        options.PropertyNameCaseInsensitive ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private static bool IsFilled(JsonPropertyInfo property) =>
        // System.Text.Json has null here for what it cannot set, get or hand to a constructor.
        property.IsExtensionData is false
        && new NullFallback<Action<object, object?>, bool>(
            property.Set,
            _ => true,
            () => IsSetByConstructor(property)
        ).Value();

    private static bool IsSetByConstructor(JsonPropertyInfo property) =>
        new NullFallback<Func<object, object?>, bool>(
            property.Get,
            _ =>
                new NullFallback<JsonParameterInfo, bool>(
                    property.AssociatedParameter,
                    _ => true,
                    () => false
                ).Value(),
            () => false
        ).Value();

    private static bool RefusesNull(JsonElement json, JsonPropertyInfo property, JsonTypeInfo shape) =>
        CanRead(json, shape) is false
        || (property.Options.RespectNullableAnnotations && AllowsNull(property) is false && StaysNull(json, shape));

    private static bool StaysNull(JsonElement json, JsonTypeInfo shape) =>
        // System.Text.Json answers null for the JSON literal null, unless a converter makes a value of it.
        new NullFallback<object, bool>(
            json.Deserialize(shape),
            _ => false,
            () => true
        ).Value();

    private static bool AllowsNull(JsonPropertyInfo property) =>
        // System.Text.Json has null here for a member no constructor takes.
        new NullFallback<JsonParameterInfo, bool>(
            property.AssociatedParameter,
            parameter => parameter.IsNullable,
            () => property.IsSetNullable
        ).Value();

    private static bool HasOwnFormat(JsonPropertyInfo property, JsonTypeInfo shape) =>
        // System.Text.Json has null here for a member without an attribute for it.
        new object?[] { property.CustomConverter, property.NumberHandling, shape.NumberHandling }
            .OfType<object>()
            .Any();
}
