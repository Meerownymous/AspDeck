using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace AspDeck.Tests.Logger;

/// <summary>
/// Scope provider that notes the text of each scope in the given queue.
/// </summary>
public sealed class NotingExternalScopeProvider(ConcurrentQueue<string> notes) : IExternalScopeProvider
{
    private readonly LoggerExternalScopeProvider scopes = new();

    public void ForEachScope<TState>(Action<object?, TState> callback, TState state) =>
        scopes.ForEachScope(callback, state);

    public IDisposable Push(object? state)
    {
        notes.Enqueue($"{state}");
        return scopes.Push(state);
    }
}
