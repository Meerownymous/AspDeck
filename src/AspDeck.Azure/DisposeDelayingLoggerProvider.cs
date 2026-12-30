using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AspDeck.Azure;

/// <summary>
/// Logger provider that writes nothing and waits when it is disposed.
/// </summary>
public sealed class DisposeDelayingLoggerProvider(TimeSpan delay) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => NullLogger.Instance;

    public void Dispose() => Thread.Sleep(delay);
}
