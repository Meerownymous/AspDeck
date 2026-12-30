using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace AspDeck.Tests.Logger;

/// <summary>
/// Logger provider that only adds its messages to the given queue when it is disposed.
/// </summary>
public sealed class BufferingLoggerProvider(ConcurrentQueue<string> messages) : ILoggerProvider
{
    private readonly ConcurrentQueue<string> bufferedMessages = new();

    public ILogger CreateLogger(string categoryName) => new MessageNotingLogger(bufferedMessages);

    public void Dispose()
    {
        foreach (var message in bufferedMessages)
            messages.Enqueue(message);
    }
}
