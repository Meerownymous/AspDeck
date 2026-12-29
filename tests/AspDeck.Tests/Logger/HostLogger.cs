using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AspDeck.Tests.Logger;

/// <summary>
/// Logger of a host for one category.
/// </summary>
public sealed class HostLogger(IHost host, string category) : ILogger
{
    private readonly Lazy<ILogger> logger =
        new(() =>
            host.Services
                .GetRequiredService<ILoggerFactory>()
                .CreateLogger(category)
        );

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => logger.Value.BeginScope(state);

    public bool IsEnabled(LogLevel logLevel) => logger.Value.IsEnabled(logLevel);

    public void Log<TState>(
        LogLevel logLevel,
        EventId eventId,
        TState state,
        Exception? exception,
        Func<TState, Exception?, string> formatter
    ) => logger.Value.Log(logLevel, eventId, state, exception, formatter);
}
