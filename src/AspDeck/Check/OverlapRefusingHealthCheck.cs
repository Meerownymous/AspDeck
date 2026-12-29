using System.Runtime.CompilerServices;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace AspDeck.Check;

/// <summary>
/// Health check that fails at once while an earlier run still hangs.
/// </summary>
// A caller who cancels waits no longer, also if the run ignores the signal or blocks its thread.
public sealed class OverlapRefusingHealthCheck : HealthCheckEnvelope
{
    /// <summary>
    /// Health check that does not overlap itself.
    /// </summary>
    public OverlapRefusingHealthCheck(IHealthCheck inner) : this(inner, new StrongBox<int>())
    { }

    private OverlapRefusingHealthCheck(IHealthCheck inner, StrongBox<int> runs) : base((context, cancel) =>
        Interlocked.Exchange(ref runs.Value, 1) == 0
            ? Task
                .Run(() => ResultAtEnd(inner, runs, context, cancel), CancellationToken.None)
                .WaitAsync(cancel)
            : Task.FromResult(
                new HealthCheckResult(context.Registration.FailureStatus, "An earlier run of the check still hangs.")
            )
    )
    { }

    private static async Task<HealthCheckResult> ResultAtEnd(
        IHealthCheck inner,
        StrongBox<int> runs,
        HealthCheckContext context,
        CancellationToken cancel
    )
    {
        try
        {
            return await inner.CheckHealthAsync(context, cancel);
        }
        finally
        {
            Volatile.Write(ref runs.Value, 0);
        }
    }
}
