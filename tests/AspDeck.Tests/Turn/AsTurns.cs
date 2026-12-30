namespace AspDeck.Tests.Turn;

/// <summary>
/// Turns made of a function.
/// </summary>
public sealed class AsTurns(Func<string, Guid, TimeSpan, CancellationToken, Task<bool>> take) : ITurns
{
    public Task<bool> Take(string name, Guid holder, TimeSpan span, CancellationToken cancel = default) =>
        take(name, holder, span, cancel);
}
