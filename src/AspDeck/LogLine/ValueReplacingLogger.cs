using System.Collections;
using Microsoft.Extensions.Logging;

namespace AspDeck.LogLine;

/// <summary>
/// Logger that writes others in place of the values that the given functions find.
/// </summary>
// The last function that finds a value counts. It finds an element of a list and the result of another function too.
public sealed class ValueReplacingLogger(
    ILogger inner,
    Func<object[], ILookup<object, object>>[] replacements
) : ILogger
{
    private const string PATTERN_NAME = "{OriginalFormat}";

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        var replacedStates = ReplacedOrHiddenStates([state]);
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
                ReplacedOrHiddenStates(
                    new[] { state }
                        .OfType<object>()
                        .ToArray()
                );
            if (replacedStates.Length == 0)
                inner.Log(logLevel, eventId, state, exception, formatter);
            else
                inner.Log(logLevel, eventId, replacedStates[0], exception, (text, _) => $"{text}");
        }
    }

    private object[] ReplacedOrHiddenStates(object[] states)
    {
        var namedValues =
            new LogStateValues(states)
                .ToArray();
        object[] shownStates =
        [
            WithContents(namedValues, _ => "[hidden]")
        ];
        try
        {
            shownStates = ReplacedStates(states, namedValues);
        }
        catch
        { }
        return shownStates;
    }

    private object[] ReplacedStates(object[] states, KeyValuePair<string, object>[] namedValues)
    {
        var contents =
            namedValues.Length == 0
                ? states
                : namedValues
                    .Where(value => value.Key != PATTERN_NAME)
                    .Select(value => value.Value)
                    .ToArray();
        var results = Results([.. states, .. contents], contents, replacements);
        return
            results.Any(result => result.Shown.Count > 0)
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
        Func<object[], ILookup<object, object>>[] replacements
    )
    {
        var results =
            replacements
                .Reverse()
                .Select(replacement =>
                    new Result(
                        replacement(contents),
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
                    replacements
                ),
                []
            )
        ];
    }

    private static ILookup<object, object> ShownLists(
        object[] contents,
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
                            queries.Contains(list, ReferenceEqualityComparer.Instance),
                            replacements
                        ),
                    (list, shown) => new KeyValuePair<object, object>(list, shown)
                ).ToLookup(pair => pair.Key, pair => pair.Value, ReferenceEqualityComparer.Instance);
    }

    private static object[][] ShownElements(
        object[] elements,
        bool isQuery,
        Func<object[], ILookup<object, object>>[] replacements
    )
    {
        var results = Results(elements, [], replacements);
        return
            isQuery || results.Any(result => result.Shown.Count > 0)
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
                        Results([shown], [shown], result.OtherReplacements)
                    )
                )
        );

    private sealed record Result(
        ILookup<object, object> Shown,
        Func<object[], ILookup<object, object>>[] OtherReplacements
    );
}
