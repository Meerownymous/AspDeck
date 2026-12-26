using Microsoft.Extensions.Hosting;

namespace AspDeck.Host
{
    /// <summary>
    /// Host that behaves as the given one.
    /// </summary>
    public abstract class HostEnvelope : IHost
    {
        private readonly IHost inner;

        public HostEnvelope(IHost inner)
        {
            this.inner = inner;
        }

        public IServiceProvider Services => this.inner.Services;
        public void Dispose() => this.inner.Dispose();
        public Task StartAsync(CancellationToken cancellationToken = default) =>
            this.inner.StartAsync(cancellationToken);
        public Task StopAsync(CancellationToken cancellationToken = default) =>
            this.inner.StopAsync(cancellationToken);
    }
}

