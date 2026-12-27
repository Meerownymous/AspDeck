using Tonga.Enumerable;

namespace AspDeck.Tests;

/// <summary>
/// Every row of the given length that the items can form, repeats included.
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
