using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AspDeck.LogLine;

/// <summary>
/// Logger that writes only the values with a known name.
/// </summary>
// A line has [hidden] in place of any other value, and a scope leaves it out.
// A line without a text pattern, or with one of the refused names, is not written.
public sealed class NameCheckingLogger(ILogger inner, string[] knownNames, string[] refusedNames) : ILogger
{
    private const string PATTERN_NAME = "{OriginalFormat}";

    private readonly HashSet<string> knownNames = [.. knownNames];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        var known =
            new LogStateValues(state)
                .Where(value => knownNames.Contains(value.Key))
                .ToArray();
        return
            (known.Length == 0 ? NullLogger.Instance : inner)
                .BeginScope(new TextFormingLogValues(known));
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
            var values =
                new LogStateValues(
                    new[] { state }
                        .OfType<object>()
                        .ToArray()
                ).ToArray();
            if (IsWritable(values))
                inner.Log(
                    logLevel,
                    eventId,
                    new TextFormingLogValues(
                        values
                            .Select(KnownOrHidden)
                            .ToArray()
                    ),
                    exception,
                    (text, _) => $"{text}"
                );
        }
    }

    private bool IsWritable(KeyValuePair<string, object>[] values) =>
        values.Any(value => value.Key == PATTERN_NAME)
        && values.Any(value => refusedNames.Contains(value.Key)) is false;

    private KeyValuePair<string, object> KnownOrHidden(KeyValuePair<string, object> value) =>
        value.Key == PATTERN_NAME || knownNames.Contains(value.Key)
            ? value
            : new(value.Key, "[hidden]");
}
