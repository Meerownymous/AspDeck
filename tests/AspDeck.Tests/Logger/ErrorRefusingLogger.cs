using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AspDeck.Tests.Logger;

/// <summary>
/// Logger that throws on each error.
/// </summary>
public sealed class ErrorRefusingLogger : ILogger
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
            throw new TimeoutException();
    }
}
