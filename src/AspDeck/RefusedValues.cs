using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AspDeck.Null;

namespace AspDeck;

/// <summary>
/// Values that are missing in a JSON document or can't be read.
/// </summary>
// A member with its own converter or number handling counts as readable.
public sealed class RefusedValues(JsonElement json, JsonTypeInfo shape) : IEnumerable<RefusedValue>
{
    private const string MISSING = "The value is missing.";
    private const string UNREADABLE = "The value cannot be read.";

    public IEnumerator<RefusedValue> GetEnumerator() =>
        RefusedAt("", json, shape, [])
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<RefusedValue> RefusedAt(
        string path,
        JsonElement json,
        JsonTypeInfo shape,
        IEnumerable<NullabilityInfo> declared
    ) =>
        (shape.Kind, json.ValueKind) switch
        {
            (JsonTypeInfoKind.Object, JsonValueKind.Object) => RefusedMembers(path, json, shape),
            (JsonTypeInfoKind.Enumerable, JsonValueKind.Array) => RefusedElements(path, json, shape, declared),
            (JsonTypeInfoKind.Dictionary, JsonValueKind.Object) => RefusedEntries(path, json, shape, declared),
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
            new FilledProperties(DerivedOrUnderlyingShape(json, shape))
        )
        {
            var memberPath = MemberPath(path, property.Name);
            if (valuesByName.Contains(property.Name) is false && property.IsRequired)
                yield return new(memberPath, MISSING);
            foreach (var value in valuesByName[property.Name].Where(_ => HasOwnFormat(property, shape) is false))
            {
                var valueShape = shape.Options.GetTypeInfo(property.PropertyType);
                var allowsNull = AllowsNull(property);
                if (value.ValueKind != JsonValueKind.Null)
                    foreach (
                        var refused in
                        RefusedAt(
                            memberPath,
                            value,
                            valueShape,
                            new PropertyNullability(property)
                        )
                    )
                        yield return refused;
                else if (RefusesNull(value, valueShape, allowsNull is false))
                    yield return new(memberPath, MISSING);
            }
        }
    }

    private static IEnumerable<RefusedValue> RefusedElements(
        string path,
        JsonElement json,
        JsonTypeInfo shape,
        IEnumerable<NullabilityInfo> declared
    ) =>
        RefusedItems(
            json.EnumerateArray()
                .Select((element, index) => ($"{path}[{index}]", element)),
            shape,
            declared
        );

    private static IEnumerable<RefusedValue> RefusedEntries(
        string path,
        JsonElement json,
        JsonTypeInfo shape,
        IEnumerable<NullabilityInfo> declared
    ) =>
        RefusedItems(
            json.EnumerateObject()
                .Select(entry => (MemberPath(path, entry.Name), entry.Value)),
            shape,
            declared
        );

    private static IEnumerable<RefusedValue> RefusedItems(
        IEnumerable<(string Path, JsonElement Json)> items,
        JsonTypeInfo shape,
        IEnumerable<NullabilityInfo> declared
    )
    {
        var nullability =
            new ItemNullability(shape, declared)
                .ToArray();
        var refusesNull =
            new NullItemRefusal(shape, nullability)
                .Value();
        return
            ElementShapes(shape)
                .SelectMany(itemShape =>
                    items.SelectMany(item =>
                        item.Json.ValueKind != JsonValueKind.Null
                            ? RefusedAt(item.Path, item.Json, itemShape, nullability)
                            : RefusesNull(item.Json, itemShape, refusesNull)
                                ? [new(item.Path, MISSING)]
                                : []
                    )
                );
    }

    private static string MemberPath(string path, string name) => path.Length == 0 ? name : $"{path}.{name}";

    private static JsonTypeInfo[] ElementShapes(JsonTypeInfo shape) =>
        new NullFallback<Type, JsonTypeInfo[]>(
            shape.ElementType,
            element =>
            [
                shape.Options.GetTypeInfo(element)
            ],
            () => []
        ).Value();

    private static JsonTypeInfo DerivedOrUnderlyingShape(JsonElement json, JsonTypeInfo shape) =>
        shape.Options.GetTypeInfo(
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
            readable = false;
        }
        return readable;
    }

    private static StringComparer NameComparer(JsonSerializerOptions options) =>
        options.PropertyNameCaseInsensitive ? StringComparer.OrdinalIgnoreCase : StringComparer.Ordinal;

    private static bool RefusesNull(JsonElement json, JsonTypeInfo shape, bool isDeclaredNotNull) =>
        CanRead(json, shape) is false
        || (shape.Options.RespectNullableAnnotations && isDeclaredNotNull && StaysNull(json, shape));

    private static bool StaysNull(JsonElement json, JsonTypeInfo shape) =>
        new NullFallback<object, bool>(
            json.Deserialize(shape),
            _ => false,
            () => true
        ).Value();

    private static bool AllowsNull(JsonPropertyInfo property) =>
        new NullFallback<JsonParameterInfo, bool>(
            property.AssociatedParameter,
            parameter => parameter.IsNullable,
            () => property.IsSetNullable
        ).Value();

    private static bool HasOwnFormat(JsonPropertyInfo property, JsonTypeInfo shape) =>
        new object?[] { property.CustomConverter, property.NumberHandling, shape.NumberHandling }
            .OfType<object>()
            .Any();
}
