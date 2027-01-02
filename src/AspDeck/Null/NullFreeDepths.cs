using System.Collections;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace AspDeck.Null;

/// <summary>
/// Depths at which a declared list may not hold null: 0 for its own values, 1 for the values of the lists in it.
/// </summary>
// If the declaration is unknown, a list may not hold null. A class that doesn't name its values may. In a list that
// contains lists of its own class, only the outermost one counts.
public sealed class NullFreeDepths(
    Type list,
    IEnumerable<NullabilityInfo> declaration,
    JsonSerializerOptions options
) : IEnumerable<int>
{
    /// <summary>
    /// Depths in the list of a property.
    /// </summary>
    public NullFreeDepths(JsonPropertyInfo property) : this(
        property.PropertyType,
        Declaration(property),
        property.Options
    )
    { }

    public IEnumerator<int> GetEnumerator() =>
        Depths(
            options.GetTypeInfo(list),
            declaration,
            []
        ).GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<int> Depths(
        JsonTypeInfo list,
        IEnumerable<NullabilityInfo> declaration,
        Type[] outerLists
    )
    {
        if (IsList(list) && outerLists.Contains(list.Type) is false)
        {
            var valueDeclaration = ValueDeclaration(list, declaration);
            if (NamesValues(list) && valueDeclaration.All(IsNotNull))
                yield return outerLists.Length;
            foreach (var value in DeclaredValues(list))
                foreach (var depth in InnerDepths(list, value, valueDeclaration, outerLists))
                    yield return depth;
        }
    }

    private static IEnumerable<int> InnerDepths(
        JsonTypeInfo list,
        Type value,
        IEnumerable<NullabilityInfo> valueDeclaration,
        Type[] outerLists
    ) =>
        Depths(
            list.Options.GetTypeInfo(value),
            valueDeclaration,
            [.. outerLists, list.Type]
        );

    private static bool IsList(JsonTypeInfo shape) =>
        shape.Kind is JsonTypeInfoKind.Enumerable or JsonTypeInfoKind.Dictionary;

    private static NullabilityInfo[] ValueDeclaration(JsonTypeInfo list, IEnumerable<NullabilityInfo> declaration) =>
        declaration
            .SelectMany(declared =>
                new[] { declared.ElementType }
                    .OfType<NullabilityInfo>()
                    .Concat(declared.GenericTypeArguments)
            ).Where(part => part.Type == list.ElementType)
            .TakeLast(1)
            .ToArray();

    private static bool NamesValues(JsonTypeInfo list) =>
        DeclaredValues(list)
            .Any(value =>
                value.IsValueType is false
                && (list.Type.IsArray || list.Type.GenericTypeArguments.Contains(value))
            );

    private static IEnumerable<Type> DeclaredValues(JsonTypeInfo list) =>
        new[] { list.ElementType }
            .OfType<Type>();

    private static bool IsNotNull(NullabilityInfo declared) => declared.WriteState == NullabilityState.NotNull;

    private static IEnumerable<NullabilityInfo> Declaration(JsonPropertyInfo property)
    {
        var nullability = new NullabilityInfoContext();
        var members = new[] { property.AttributeProvider };
        foreach (var member in members.OfType<PropertyInfo>())
            yield return nullability.Create(member);
        foreach (var member in members.OfType<FieldInfo>())
            yield return nullability.Create(member);
    }
}
