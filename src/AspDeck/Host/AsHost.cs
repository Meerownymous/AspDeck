using Microsoft.Extensions.Hosting;

namespace AspDeck.Host;

/// <summary>
/// Host made of a function.
/// </summary>
public sealed class AsHost : IHost
{
    private readonly Lazy<IHost> host;

    public AsHost(Func<IHost> host) =>
        this.host = new Lazy<IHost>(host.Invoke);

    public IServiceProvider Services => this.host.Value.Services;
    public void Dispose() => this.host.Value.Dispose();

    public Task StartAsync(CancellationToken cancellationToken = default) =>
        this.host.Value.StartAsync(cancellationToken);

    public Task StopAsync(CancellationToken cancellationToken = default) =>
        this.host.Value.StopAsync(cancellationToken);
}

