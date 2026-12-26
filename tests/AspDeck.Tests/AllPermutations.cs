using Tonga.Enumerable;

namespace AspDeck.Tests;

/// <summary>
/// The given items in every possible order.
/// </summary>
public sealed class AllPermutations<T>(params T[] items) : EnumerableEnvelope<T[]>(
    () =>
        items.Length == 0
            ? [[]]
            : items
                .AsMapped((first, index) =>
                    new AllPermutations<T>([.. items[..index], .. items[(index + 1)..]])
                        .AsMapped<T[], T[]>(rest => [first, .. rest])
                ).AsJoined()
);
