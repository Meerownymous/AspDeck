using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AspDeck.LogLine;

/// <summary>
/// Logger that writes only the values with a known name.
/// </summary>
// A line shows [redacted] instead of any other value, and a scope leaves the value out. A line is left out if it has no
// text pattern, if its pattern has several lines, or if it has a refused name. A non-standard HTTP method becomes
// [redacted] too.
public sealed class NameCheckingLogger(ILogger inner, string[] knownNames, string[] refusedNames) : ILogger
{
    private const string PATTERN_NAME = "{OriginalFormat}";

    private readonly string[] methodNames = ["Method", "HttpMethod"];

    private readonly string[] standardMethods =
    [
        "CONNECT", "DELETE", "GET", "HEAD", "OPTIONS", "PATCH", "POST", "PUT", "QUERY", "TRACE"
    ];

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        var knownValues =
            new LogStateValues(state)
                .Where(IsKnown)
                .ToArray();
        return
            (knownValues.Length == 0 ? NullLogger.Instance : inner)
                .BeginScope(new TextFormingLogValues(knownValues));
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
                            .Select(KnownOrRedacted)
                            .ToArray()
                    ),
                    exception,
                    (text, _) => $"{text}"
                );
        }
    }

    private bool IsWritable(KeyValuePair<string, object>[] values) =>
        values.Any(value => value.Key == PATTERN_NAME && $"{value.Value}".Contains('\n') is false)
        && values.Any(value => refusedNames.Contains(value.Key)) is false;

    private KeyValuePair<string, object> KnownOrRedacted(KeyValuePair<string, object> value) =>
        value.Key == PATTERN_NAME || IsKnown(value)
            ? value
            : new(value.Key, "[redacted]");

    private bool IsKnown(KeyValuePair<string, object> value) =>
        knownNames.Contains(value.Key)
        && (methodNames.Contains(value.Key) is false || standardMethods.Contains($"{value.Value}"));
}
