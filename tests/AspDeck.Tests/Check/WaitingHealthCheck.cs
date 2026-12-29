using AspDeck.Check;

namespace AspDeck.Tests.Check;

/// <summary>
/// Health check that waits until it is stopped, and then completes the given task.
/// </summary>
public sealed class WaitingHealthCheck(TaskCompletionSource stopped) : HealthCheckEnvelope(
    () => "database",
    async stop =>
    {
        using var note = stop.Register(() => stopped.TrySetResult());
        await stopped.Task;
        return true;
    }
);
