using System.Collections;

namespace AspDeck.Null;

/// <summary>
/// The given list and the lists in it that have a null where a value has to be.
/// </summary>
// Depth 0 is the given list, and depth 1 are the lists that are its values. A dictionary counts as a list of its values.
public sealed class IncompleteLists(object list, IEnumerable<int> nullFreeDepths) : IEnumerable<object>
{
    public IEnumerator<object> GetEnumerator() =>
        nullFreeDepths
            .SelectMany(depth => ListsAt(depth, list))
            .Where(MissesValue)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static IEnumerable<object> ListsAt(int depth, object list) =>
        depth == 0
            ? [list]
            : ListsAt(depth - 1, list)
                .SelectMany(outerList =>
                    Values(outerList)
                        .OfType<object>()
                );

    private static bool MissesValue(object list)
    {
        var missesValue = false;
        foreach (var value in Values(list))
            missesValue = missesValue || value is not { };
        return missesValue;
    }

    private static IEnumerable Values(object list) =>
#pragma warning disable SNIP1022_ClassQuestion
        list switch
        {
            IDictionary dictionary => dictionary.Values,
            IEnumerable values => values,
            _ => Array.Empty<object>()
        };
#pragma warning restore SNIP1022_ClassQuestion
}
