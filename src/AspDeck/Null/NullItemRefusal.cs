using System.Reflection;
using System.Text.Json.Serialization.Metadata;

namespace AspDeck.Null;

/// <summary>
/// Whether a list or dictionary refuses null as an item.
/// </summary>
// An item of an unknown nullability is refused, unless the class of the list doesn't name its items. A struct can't be null.
public sealed class NullItemRefusal(JsonTypeInfo list, IEnumerable<NullabilityInfo> items) : NonNullEnvelope<bool>(() =>
    new[] { list.ElementType }
        .OfType<Type>()
        .Any(item =>
            item.IsValueType is false
            && (list.Type.IsArray || list.Type.GenericTypeArguments.Contains(item))
        )
    && items.All(item => item.WriteState == NullabilityState.NotNull)
);
