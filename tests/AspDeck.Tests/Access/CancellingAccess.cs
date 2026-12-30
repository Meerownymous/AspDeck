using AspDeck.Access;

namespace AspDeck.Tests.Access;

/// <summary>
/// Slow access for everyone that cancels the given source on each call.
/// </summary>
public sealed class CancellingAccess(CancellationTokenSource cancellation) : AccessEnvelope(
    async (_, cancel) =>
    {
        await cancellation.CancelAsync();
        await Task.Delay(5_000, cancel);
        return true;
    },
    () => false
);
