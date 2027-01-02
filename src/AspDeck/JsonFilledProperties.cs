using System.Collections;
using System.Text.Json.Serialization.Metadata;
using AspDeck.Null;

namespace AspDeck;

/// <summary>
/// Properties of a record that get their value from JSON.
/// </summary>
// The property for unknown members is not one of them.
public sealed class JsonFilledProperties(JsonTypeInfo record) : IEnumerable<JsonPropertyInfo>
{
    public IEnumerator<JsonPropertyInfo> GetEnumerator() =>
        record.Properties
            .Where(IsFilled)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static bool IsFilled(JsonPropertyInfo property) =>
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
}
