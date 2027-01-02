using System.Collections;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using AspDeck.Null;

namespace AspDeck;

/// <summary>
/// Values that are missing in a JSON document or can't be read.
/// </summary>
// A member with its own converter or number handling counts as readable. A property that no constructor sets is only
// named if every other value of its record can be read.
public sealed class RefusedValues(JsonElement json, JsonTypeInfo shape) : IEnumerable<RefusedValue>
{
    private const string MISSING = "The value is missing.";
    private const string UNREADABLE = "The value cannot be read.";

    public IEnumerator<RefusedValue> GetEnumerator() =>
        RefusedAt(
            "",
            json,
            shape,
            new NullFreeDepths(shape.Type, [], shape.Options)
        ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<RefusedValue> RefusedAt(
        string path,
        JsonElement json,
        JsonTypeInfo shape,
        IEnumerable<int> nullFreeDepths
    ) =>
        (shape.Kind, json.ValueKind) switch
        {
            (JsonTypeInfoKind.Object, JsonValueKind.Object) => RefusedMembers(path, json, shape),
            (JsonTypeInfoKind.Enumerable, JsonValueKind.Array) => RefusedElements(path, json, shape, nullFreeDepths),
            (JsonTypeInfoKind.Dictionary, JsonValueKind.Object) => RefusedEntries(path, json, shape, nullFreeDepths),
            _ => CanRead(json, shape) ? [] : [new(path, UNREADABLE)]
        };

    private static IEnumerable<RefusedValue> RefusedMembers(string path, JsonElement json, JsonTypeInfo shape)
    {
        var refusesMember = false;
        foreach (var refused in SentMembers(path, json, shape))
        {
            refusesMember = true;
            yield return refused;
        }
        if (refusesMember is false)
            foreach (var unset in UnsetMembers(path, json, shape))
                yield return unset;
    }

    private static IEnumerable<RefusedValue> UnsetMembers(string path, JsonElement json, JsonTypeInfo shape)
    {
        IDictionary reasonsByName = new Dictionary<string, string>();
        try
        {
            json.Deserialize(shape);
        }
        catch (JsonException refusal)
        {
            reasonsByName = refusal.Data;
        }
        catch (Exception)
        {
        }
        foreach (DictionaryEntry reason in reasonsByName)
            yield return
                new(
                    MemberPath(path, $"{reason.Key}"),
                    $"{reason.Value}"
                );
    }

    private static IEnumerable<RefusedValue> SentMembers(string path, JsonElement json, JsonTypeInfo shape)
    {
        var valuesByName =
            json.EnumerateObject()
                .ToLookup(
                    member => member.Name,
                    member => member.Value,
                    NameComparer(shape.Options)
                );
        foreach (var property in FilledProperties(json, shape))
        {
            var memberPath = MemberPath(path, property.Name);
            if (valuesByName.Contains(property.Name) is false && property.IsRequired)
                yield return new(memberPath, MISSING);
            foreach (var value in valuesByName[property.Name].Where(_ => HasOwnFormat(property, shape) is false))
                foreach (var refused in RefusedMember(memberPath, value, property))
                    yield return refused;
        }
    }

    private static IEnumerable<JsonPropertyInfo> FilledProperties(JsonElement json, JsonTypeInfo shape) =>
        new JsonFilledProperties(DerivedOrUnderlyingShape(json, shape));

    private static IEnumerable<RefusedValue> RefusedMember(
        string path,
        JsonElement json,
        JsonPropertyInfo property
    )
    {
        var shape = property.Options.GetTypeInfo(property.PropertyType);
        return
            json.ValueKind == JsonValueKind.Null
                ? MissingValue(
                    path,
                    json,
                    shape,
                    AllowsNull(property) is false
                )
                : RefusedAt(
                    path,
                    json,
                    shape,
                    new NullFreeDepths(property)
                );
    }

    private static RefusedValue[] MissingValue(
        string path,
        JsonElement json,
        JsonTypeInfo shape,
        bool isDeclaredNotNull
    ) =>
        RefusesNull(json, shape, isDeclaredNotNull)
            ? [new(path, MISSING)]
            : [];

    private static IEnumerable<RefusedValue> RefusedElements(
        string path,
        JsonElement json,
        JsonTypeInfo shape,
        IEnumerable<int> nullFreeDepths
    ) =>
        RefusedListValues(
            json.EnumerateArray()
                .Select((element, index) => ($"{path}[{index}]", element)),
            shape,
            nullFreeDepths
        );

    private static IEnumerable<RefusedValue> RefusedEntries(
        string path,
        JsonElement json,
        JsonTypeInfo shape,
        IEnumerable<int> nullFreeDepths
    ) =>
        RefusedListValues(
            json.EnumerateObject()
                .Select(entry => (MemberPath(path, entry.Name), entry.Value)),
            shape,
            nullFreeDepths
        );

    private static IEnumerable<RefusedValue> RefusedListValues(
        IEnumerable<(string Path, JsonElement Json)> values,
        JsonTypeInfo shape,
        IEnumerable<int> nullFreeDepths
    )
    {
        var depthsInList = nullFreeDepths.ToArray();
        return
            ElementShapes(shape)
                .SelectMany(valueShape =>
                    values.SelectMany(value =>
                        value.Json.ValueKind == JsonValueKind.Null
                            ? MissingValue(
                                value.Path,
                                value.Json,
                                valueShape,
                                depthsInList.Contains(0)
                            )
                            : RefusedAt(
                                value.Path,
                                value.Json,
                                valueShape,
                                depthsInList
                                    .Where(depth => depth > 0)
                                    .Select(depth => depth - 1)
                            )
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
