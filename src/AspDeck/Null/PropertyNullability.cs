using System.Collections;
using System.Reflection;
using System.Text.Json.Serialization.Metadata;

namespace AspDeck.Null;

/// <summary>
/// What the declaration of a property says about null.
/// </summary>
// It is empty if the property has no declaration.
public sealed class PropertyNullability(JsonPropertyInfo property) : IEnumerable<NullabilityInfo>
{
    public IEnumerator<NullabilityInfo> GetEnumerator()
    {
        var declarations = new[] { property.AttributeProvider };
        var nullability = new NullabilityInfoContext();
        return
            declarations
                .OfType<PropertyInfo>()
                .Select(nullability.Create)
                .Concat(
                    declarations
                        .OfType<FieldInfo>()
                        .Select(nullability.Create)
                ).GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
