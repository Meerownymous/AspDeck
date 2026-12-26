using Tonga.Enumerable;

namespace AspDeck.Tests;

/// <summary>
/// The given items in every possible order.
/// </summary>
public sealed class AllPermutations<T>(params T[] items) : EnumerableEnvelope<T[]>(
    new AsEnumerable<T[]>(() =>
        Permutations(items)
            .GetEnumerator()
    )
)
{
    private static IEnumerable<T[]> Permutations(T[] items) =>
        items.Length == 0
            ? [[]]
            : items.SelectMany((first, index) =>
                Permutations([.. items[..index], .. items[(index + 1)..]])
                    .Select<T[], T[]>(rest => [first, .. rest])
            );
}
