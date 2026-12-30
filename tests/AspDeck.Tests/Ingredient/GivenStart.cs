using Microsoft.Extensions.Hosting;

namespace AspDeck.Tests.Ingredient;

/// <summary>
/// Hosted service that runs the given function when it starts.
/// </summary>
public sealed class GivenStart(Func<Task> start) : IHostedService
{
    public Task StartAsync(CancellationToken cancellationToken) => start();

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
