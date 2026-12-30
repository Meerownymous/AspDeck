using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace AspDeck.Tests.Logger;

/// <summary>
/// Logger provider that throws when it is disposed.
/// </summary>
public sealed class DisposeRefusingLoggerProvider : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new MessageNotingLogger(new ConcurrentQueue<string>());

    public void Dispose() => throw new TimeoutException();
}
