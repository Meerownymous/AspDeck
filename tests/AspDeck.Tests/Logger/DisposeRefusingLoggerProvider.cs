using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace AspDeck.Tests.Logger;

/// <summary>
/// Logger provider that throws as it is disposed.
/// </summary>
public sealed class DisposeRefusingLoggerProvider : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => NullLogger.Instance;

    public void Dispose() => throw new TimeoutException();
}
