using Microsoft.Extensions.Hosting;

namespace AspDeck.Host;

/// <summary>
/// Work that an app repeats from when it starts until it stops.
/// </summary>
// The work returns how long to pause after it. When the app stops, the work gets a signal, and a pause ends early.
public sealed class RepeatedWork(
    Func<CancellationToken, Task> waitAtFirst,
    Func<CancellationToken, Task<TimeSpan>> runAsNextPause,
    TimeProvider clock,
    IHostApplicationLifetime lifetime
) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var appStart = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var started = lifetime.ApplicationStarted.Register(() => appStart.TrySetResult());
        using var stopSource = new CancellationTokenSource();
        using var stopping = lifetime.ApplicationStopping.Register(() => stopSource.CancelAsync());
        using var disposing = stoppingToken.Register(() => stopSource.CancelAsync());
        var cancel = stopSource.Token;
        try
        {
            await appStart.Task.WaitAsync(cancel);
            await waitAtFirst(cancel);
            while (cancel.IsCancellationRequested is false)
            {
                var pause = await runAsNextPause(cancel);
                await Task.Delay(pause, clock, cancel);
            }
        }
        catch (OperationCanceledException) when (cancel.IsCancellationRequested)
        { }
    }
}
