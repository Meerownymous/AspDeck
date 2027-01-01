using System.Collections;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json.Serialization.Metadata;

namespace AspDeck.Null;

/// <summary>
/// Checks that tell whether lists or dictionaries of one shape hold a null that their declaration refuses.
/// </summary>
// They look into nested lists, but not into a record or an ImmutableArray without a value. In a list that contains lists
// of its own class, they only check the outermost one. There are none if the shape refuses no null.
public sealed class NullItemChecks(JsonTypeInfo shape, IEnumerable<NullabilityInfo> declared)
    : IEnumerable<Func<IEnumerable<object>, bool>>
{
    public IEnumerator<Func<IEnumerable<object>, bool>> GetEnumerator() =>
        Checks(shape, declared, [])
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<Func<IEnumerable<object>, bool>> Checks(
        JsonTypeInfo shape,
        IEnumerable<NullabilityInfo> declared,
        IEnumerable<Type> outer
    )
    {
        if (IsList(shape) && outer.Contains(shape.Type) is false)
        {
            var nullability =
                new ItemNullability(shape, declared)
                    .ToArray();
            if (
                new NullItemRefusal(shape, nullability)
                    .Value()
            )
                yield return
                    lists =>
                        Items(lists, shape)
                            .Any(HasNull);
            foreach (var inner in InnerLists(shape))
                foreach (
                    var holdNull in
                    Checks(
                        inner,
                        nullability,
                        outer.Append(shape.Type)
                    )
                )
                    yield return
                        lists =>
                            holdNull(
                                Items(lists, shape)
                                    .SelectMany(items => items.OfType<object>())
                            );
        }
    }

    private static IEnumerable<IEnumerable> Items(IEnumerable<object> lists, JsonTypeInfo shape) =>
        shape.Kind == JsonTypeInfoKind.Dictionary
            ? lists
                .OfType<IDictionary>()
                .Select(dictionary => dictionary.Values)
            : lists
                .Where(list => IsUnset(list, shape) is false)
                .OfType<IEnumerable>();

    private static bool IsUnset(object list, JsonTypeInfo shape) =>
        shape.Type.IsValueType && list.Equals(RuntimeHelpers.GetUninitializedObject(shape.Type));

    private static IEnumerable<JsonTypeInfo> InnerLists(JsonTypeInfo list) =>
        new[] { list.ElementType }
            .OfType<Type>()
            .Select(list.Options.GetTypeInfo)
            .Where(IsList);

    private static bool IsList(JsonTypeInfo shape) =>
        shape.Kind is JsonTypeInfoKind.Enumerable or JsonTypeInfoKind.Dictionary;

    private static bool HasNull(IEnumerable items)
    {
        var found = false;
        foreach (var item in items)
            found = found || item is not { };
        return found;
    }
}
