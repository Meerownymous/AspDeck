using System.Collections;
using System.Reflection;
using System.Text.Json.Serialization.Metadata;

namespace AspDeck.Null;

/// <summary>
/// What the declaration of a list or dictionary says about null for its items.
/// </summary>
// It is empty if the declaration doesn't name the items.
public sealed class ItemNullability(JsonTypeInfo list, IEnumerable<NullabilityInfo> declared)
    : IEnumerable<NullabilityInfo>
{
    public IEnumerator<NullabilityInfo> GetEnumerator() =>
        declared
            .SelectMany(nullability =>
                new[] { nullability.ElementType }
                    .OfType<NullabilityInfo>()
                    .Concat(nullability.GenericTypeArguments)
            ).Where(item => item.Type == list.ElementType)
            .TakeLast(1)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
