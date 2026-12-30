using AspDeck.Check;

namespace AspDeck.Tests.Check;

/// <summary>
/// Health check that takes a second and a half.
/// </summary>
public sealed class SlowHealthCheck() : HealthCheckEnvelope(async cancel =>
    {
        await Task.Delay(1500, cancel);
        return true;
    }
);
