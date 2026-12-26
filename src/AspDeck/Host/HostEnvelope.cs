using Microsoft.Extensions.Hosting;

namespace AspDeck.Host;

/// <summary>
/// Host that behaves as the given one.
/// </summary>
// The function runs once, on first use.
public abstract class HostEnvelope(Func<IHost> inner) : IHost
{
    private readonly Lazy<IHost> host = new(inner);

    public IServiceProvider Services => host.Value.Services;

    public Task StartAsync(CancellationToken cancellationToken = default) =>
        host.Value.StartAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken = default) =>
        host.Value.StopAsync(cancellationToken);

    public void Dispose()
    {
        // A host nobody used holds nothing to free.
        if (host.IsValueCreated)
            host.Value.Dispose();
    }
}
