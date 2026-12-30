using System.Collections;
using Microsoft.Extensions.Logging;

namespace AspDeck.LogLine;

/// <summary>
/// Logger that replaces the values the given functions find with their results.
/// </summary>
// If several functions find a value, the last one wins. A function also finds the elements of a list and the result of
// another function. A scope keeps a list as it was when the scope began.
public sealed class ValueReplacingLogger(
    ILogger inner,
    Func<object[], ILookup<object, object>>[] replacements
) : ILogger
{
    private const string PATTERN_NAME = "{OriginalFormat}";

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        var replacedStates = ReplacedOrRedactedStates([state], true);
        return replacedStates.Length == 0 ? inner.BeginScope(state) : inner.BeginScope(replacedStates[0]);
    }

    public bool IsEnabled(LogLevel logLevel) => inner.IsEnabled(logLevel);

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    )
    {
        if (inner.IsEnabled(logLevel))
        {
            var replacedStates =
                ReplacedOrRedactedStates(
                    new[] { state }
                        .OfType<object>()
                        .ToArray(),
                    false
                );
            if (replacedStates.Length == 0)
                inner.Log(logLevel, eventId, state, exception, formatter);
            else
                inner.Log(logLevel, eventId, replacedStates[0], exception, (text, _) => $"{text}");
        }
    }

    private object[] ReplacedOrRedactedStates(object[] states, bool copiesLists)
    {
        var namedValues =
            new LogStateValues(states)
                .ToArray();
        object[] shownStates =
        [
            WithContents(namedValues, _ => "[redacted]")
        ];
        try
        {
            shownStates = ReplacedStates(states, namedValues, copiesLists);
        }
        catch
        { }
        return shownStates;
    }

    private object[] ReplacedStates(object[] states, KeyValuePair<string, object>[] namedValues, bool copiesLists)
    {
        var contents =
            namedValues.Length == 0
                ? states
                : namedValues
                    .Where(value => value.Key != PATTERN_NAME)
                    .Select(value => value.Value)
                    .ToArray();
        var results = Results([.. states, .. contents], contents, copiesLists, replacements);
        return
            (copiesLists && namedValues.Length > 0) || results.Any(result => result.Shown.Count > 0)
                ? states
                    .Select(state =>
                        ShownContents(state, results)
                            .FirstOrDefault(
                                WithContents(
                                    namedValues,
                                    content => ShownOrSame(content, results)
                                )
                            )
                    ).ToArray()
                : [];
    }

    private static TextFormingLogValues WithContents(
        KeyValuePair<string, object>[] namedValues,
        Func<object, object> contentAsShown
    ) =>
        new(
            namedValues
                .Select(value =>
                    value.Key == PATTERN_NAME
                        ? value
                        : new KeyValuePair<string, object>(
                            value.Key,
                            contentAsShown(value.Value)
                        )
                ).ToArray()
        );

    private static Result[] Results(
        object[] contents,
        object[] possibleLists,
        bool copiesLists,
        Func<object[], ILookup<object, object>>[] replacements
    )
    {
        var results =
            replacements
                .Reverse()
                .Select(replacement =>
                    new Result(
                        replacement(contents),
                        copiesLists,
                        replacements
                            .Where(other => other != replacement)
                            .ToArray()
                    )
                ).ToArray();
        return
        [
            .. results,
            new Result(
                ShownLists(
                    possibleLists
                        .Where(content => results.All(result => result.Shown.Contains(content) is false))
                        .ToArray(),
                    copiesLists,
                    replacements
                ),
                false,
                []
            )
        ];
    }

    private static ILookup<object, object> ShownLists(
        object[] contents,
        bool copiesLists,
        Func<object[], ILookup<object, object>>[] replacements
    )
    {
        var texts =
            contents
                .OfType<string>()
                .ToArray<object>();
        object[] queries =
        [
            .. contents.OfType<IEnumerator>(),
            .. contents.OfType<IQueryable>()
        ];
        return
            contents
                .OfType<IEnumerable>()
                .Where(list => texts.Contains(list, ReferenceEqualityComparer.Instance) is false)
                .SelectMany(
                    list =>
                        ShownElements(
                            list
                                .Cast<object>()
                                .ToArray(),
                            copiesLists || queries.Contains(list, ReferenceEqualityComparer.Instance),
                            replacements
                        ),
                    (list, shown) => new KeyValuePair<object, object>(list, shown)
                ).ToLookup(pair => pair.Key, pair => pair.Value, ReferenceEqualityComparer.Instance);
    }

    private static object[][] ShownElements(
        object[] elements,
        bool copiesLists,
        Func<object[], ILookup<object, object>>[] replacements
    )
    {
        var results = Results(elements, [], false, replacements);
        return
            copiesLists || results.Any(result => result.Shown.Count > 0)
                ?
                [
                    elements
                        .Select(element => ShownOrSame(element, results))
                        .ToArray()
                ]
                : [];
    }

    private static object ShownOrSame(object content, Result[] results) =>
        ShownContents(content, results)
            .FirstOrDefault(content);

    private static IEnumerable<object> ShownContents(object content, Result[] results) =>
        results.SelectMany(result =>
            result.Shown[content]
                .Select(shown =>
                    ShownOrSame(
                        shown,
                        Results([shown], [shown], result.CopiesLists, result.OtherReplacements)
                    )
                )
        );

    private sealed record Result(
        ILookup<object, object> Shown,
        bool CopiesLists,
        Func<object[], ILookup<object, object>>[] OtherReplacements
    );
}
