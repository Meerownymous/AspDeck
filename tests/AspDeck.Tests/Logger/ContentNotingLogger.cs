using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AspDeck.Tests.Logger;

/// <summary>
/// Logger that notes the text of each line and scope, with its values as JSON if they have one.
/// </summary>
public sealed class ContentNotingLogger(string category, ConcurrentQueue<string> notes) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
    {
        notes.Enqueue($"{category} scope: {state} | {JsonOrText(state)}");
        return NullLogger.Instance.BeginScope(state);
    }

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    ) =>
        notes.Enqueue(
            $"{category}: {formatter(state, exception)} | {JsonOrText(state)}"
        );

    private static string JsonOrText<TState>(TState state)
    {
        var noted = $"{state}";
        try
        {
            noted = JsonSerializer.Serialize(state, JsonSerializerOptions.Web);
        }
        catch (NotSupportedException)
        { }
        return noted;
    }
}
