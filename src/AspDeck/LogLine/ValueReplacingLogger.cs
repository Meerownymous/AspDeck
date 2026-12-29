using System.Collections;
using Microsoft.Extensions.Logging;

namespace AspDeck.LogLine;

/// <summary>
/// Logger that writes others in place of the values that the given functions find.
/// </summary>
// The last function that finds a value counts. It finds an element of a list too, and nothing deeper.
public sealed class ValueReplacingLogger(
    ILogger inner,
    Func<object[], ILookup<object, object>>[] replacements
) : ILogger
{
    private const string PATTERN_NAME = "{OriginalFormat}";

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        var replaced = ReplacedStates([state]);
        return replaced.Length == 0 ? inner.BeginScope(state) : inner.BeginScope(replaced[0]);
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
            var replaced =
                ReplacedStates(
                    new[] { state }
                        .OfType<object>()
                        .ToArray()
                );
            if (replaced.Length == 0)
                inner.Log(logLevel, eventId, state, exception, formatter);
            else
                inner.Log(logLevel, eventId, replaced[0], exception, (text, _) => $"{text}");
        }
    }

    private object[] ReplacedStates(object[] states)
    {
        var named =
            new LogStateValues(states)
                .ToArray();
        var contents =
            named.Length == 0
                ? states
                : named
                    .Where(value => value.Key != PATTERN_NAME)
                    .Select(value => value.Value)
                    .ToArray();
        var found = Found([.. states, .. contents]);
        ILookup<object, object>[] allFound = [
            .. found,
            FoundSequences(contents, found)
        ];
        return
            allFound.Any(replaced => replaced.Count > 0)
                ? states
                    .Select(state =>
                        Replacements(state, allFound)
                            .FirstOrDefault(
                                WithReplacements(named, allFound)
                            )
                    ).ToArray()
                : [];
    }

    private static TextFormingLogValues WithReplacements(
        KeyValuePair<string, object>[] named,
        ILookup<object, object>[] found
    ) =>
        new(
            named
                .Select(value =>
                    value.Key == PATTERN_NAME
                        ? value
                        : new KeyValuePair<string, object>(
                            value.Key,
                            ReplacedOrSame(value.Value, found)
                        )
                ).ToArray()
        );

    private ILookup<object, object> FoundSequences(object[] contents, ILookup<object, object>[] found)
    {
        var texts =
            contents
                .OfType<string>()
                .ToArray<object>();
        var collections =
            contents
                .OfType<ICollection>()
                .ToArray<object>();
        return
            contents
                .OfType<IEnumerable>()
                .Where(sequence => texts.Contains(sequence, ReferenceEqualityComparer.Instance) is false)
                .Where(sequence => found.All(replaced => replaced.Contains(sequence) is false))
                .Distinct(ReferenceEqualityComparer.Instance)
                .OfType<IEnumerable>()
                .SelectMany(
                    sequence =>
                        ReplacedSequence(
                            sequence,
                            collections.Contains(sequence, ReferenceEqualityComparer.Instance)
                        ),
                    (sequence, replaced) => (Sequence: sequence, Replaced: replaced)
                ).ToLookup<(IEnumerable Sequence, object Replaced), object, object>(
                    pair => pair.Sequence,
                    pair => pair.Replaced,
                    ReferenceEqualityComparer.Instance
                );
    }

    private object[] ReplacedSequence(IEnumerable sequence, bool readableAgain)
    {
        object[] replaced = ["[hidden]"];
        try
        {
            var elements =
                sequence
                    .Cast<object>()
                    .ToArray();
            var found = Found(elements);
            replaced =
                readableAgain && found.All(shown => shown.Count == 0)
                    ? []
                    :
                    [
                        WithReplacements(elements, found)
                    ];
        }
        catch
        { }
        return replaced;
    }

    private static object[] WithReplacements(object[] elements, ILookup<object, object>[] found) =>
        elements
            .Select(element => ReplacedOrSame(element, found))
            .ToArray();

    private ILookup<object, object>[] Found(object[] values) =>
        replacements
            .Reverse()
            .Select(replacement => replacement(values))
            .ToArray();

    private static object ReplacedOrSame(object value, ILookup<object, object>[] found) =>
        Replacements(value, found)
            .FirstOrDefault(value);

    private static IEnumerable<object> Replacements(object value, ILookup<object, object>[] found) =>
        found.SelectMany(replaced => replaced[value]);
}
