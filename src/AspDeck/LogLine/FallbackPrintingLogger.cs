using Microsoft.Extensions.Logging;

namespace AspDeck.LogLine;

/// <summary>
/// Logger that prints a line to the error output if the given logger fails.
/// </summary>
public sealed class FallbackPrintingLogger(ILogger inner) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => inner.BeginScope(state);

    public bool IsEnabled(LogLevel logLevel) => inner.IsEnabled(logLevel);

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    )
    {
        try
        {
            inner.Log(logLevel, eventId, state, exception, formatter);
        }
        catch (Exception logFailure)
        {
            Console.Error.WriteLine($"{formatter(state, exception)} {exception}".TrimEnd());
            Console.Error.WriteLine($"Its log failed too. {logFailure}");
        }
    }
}
