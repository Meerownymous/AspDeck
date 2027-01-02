using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AspDeck.Tests.Logger;

/// <summary>
/// Logger that gives the exception of its first error to the given source.
/// </summary>
public sealed class ErrorNotingLogger(TaskCompletionSource<string> failure) : ILogger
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
    )
    {
        if (logLevel == LogLevel.Error)
            failure.TrySetResult($"{exception}");
    }
}
