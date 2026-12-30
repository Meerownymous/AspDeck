using System.Collections.Concurrent;

namespace AspDeck.Tests.Job;

/// <summary>
/// Jobs in memory, due by the given time.
/// </summary>
// A failed job is due at the end of time.
public sealed class RamBacklog<TJob>(Func<DateTimeOffset> now, params TJob[] jobs) : IBacklog<TJob> where TJob : notnull
{
    private readonly ConcurrentDictionary<TJob, (int FailedTries, DateTimeOffset Due)> waiting =
        new(
            jobs.Select(job =>
                new KeyValuePair<TJob, (int FailedTries, DateTimeOffset Due)>(job, (0, DateTimeOffset.MinValue))
            )
        );

    /// <summary>
    /// Jobs in memory by the clock of the machine.
    /// </summary>
    public RamBacklog(params TJob[] jobs) : this(() => DateTimeOffset.UtcNow, jobs)
    { }

    public Task<IReadOnlyList<DueJob<TJob>>> DueJobs(CancellationToken cancel = default) =>
        Task.FromResult<IReadOnlyList<DueJob<TJob>>>(
            jobs
                .SelectMany<TJob, DueJob<TJob>>(job =>
                    waiting.TryGetValue(job, out var state) && state.Due <= now()
                        ? [new(job, state.FailedTries)]
                        : []
                ).ToArray()
        );

    public Task End(TJob job, CancellationToken cancel = default)
    {
        cancel.ThrowIfCancellationRequested();
        waiting.TryRemove(job, out _);
        return Task.CompletedTask;
    }

    public Task Postpone(TJob job, int failedTries, TimeSpan pause, CancellationToken cancel = default)
    {
        cancel.ThrowIfCancellationRequested();
        waiting[job] = (failedTries, now() + pause);
        return Task.CompletedTask;
    }

    public Task Fail(TJob job, CancellationToken cancel = default)
    {
        cancel.ThrowIfCancellationRequested();
        waiting[job] = (waiting[job].FailedTries, DateTimeOffset.MaxValue);
        return Task.CompletedTask;
    }
}
