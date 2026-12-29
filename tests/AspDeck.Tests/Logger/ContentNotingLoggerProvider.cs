using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace AspDeck.Tests.Logger;

/// <summary>
/// Logger provider that notes each line and scope with its values in the given queue.
/// </summary>
public sealed class ContentNotingLoggerProvider(ConcurrentQueue<string> notes) : ILoggerProvider
{
    public ILogger CreateLogger(string categoryName) => new ContentNotingLogger(categoryName, notes);

    public void Dispose()
    { }
}
