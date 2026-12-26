using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AspDeck.Tests.Logger;

/// <summary>
/// Logger that notes the level, message and exception of each entry in the given queue.
/// </summary>
public sealed class MessageNotingLogger(ConcurrentQueue<string> messages) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull =>
        NullLogger.Instance.BeginScope(state);

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    ) => messages.Enqueue($"{logLevel}: {formatter(state, exception)} {exception}");
}
