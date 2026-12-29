using Microsoft.Extensions.Hosting;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// Hosted service that starts by the given function.
/// </summary>
public sealed class GivenStart(Func<Task> start) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => start();

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
