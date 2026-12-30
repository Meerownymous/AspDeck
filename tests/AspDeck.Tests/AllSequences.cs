using Tonga.Enumerable;

namespace AspDeck.Tests;

/// <summary>
/// Every sequence of the given length that you can build from the items, with repeats.
/// </summary>
public sealed class AllSequences<T>(int length, params T[] items) : EnumerableEnvelope<T[]>(
    () =>
        length == 0
            ? [[]]
            : items
                .SelectMany(first =>
                    new AllSequences<T>(length - 1, items)
                        .Select(T[] (rest) => [first, .. rest])
                )
);
