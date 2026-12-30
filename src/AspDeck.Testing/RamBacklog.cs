namespace AspDeck.Testing;

/// <summary>
/// Jobs in memory that become due according to the given clock.
/// </summary>
// It reads the given jobs again on each call, so a job that is added later becomes due too. Equal jobs count as one.
public sealed class RamBacklog<TJob>(TimeProvider clock, params IEnumerable<TJob> jobs) : IBacklog<TJob>
    where TJob : notnull
{
    private readonly Dictionary<TJob, JobState> statesByJob = new();
    private readonly Lock gate = new();

    /// <summary>
    /// Jobs in memory that become due according to the system clock.
    /// </summary>
    public RamBacklog(params IEnumerable<TJob> jobs) : this(TimeProvider.System, jobs)
    { }

    public Task<IReadOnlyList<DueJob<TJob>>> DueJobs(CancellationToken cancel = default)
    {
        cancel.ThrowIfCancellationRequested();
        lock (gate)
        {
            var now = clock.GetUtcNow();
            var currentJobs =
                jobs
                    .Distinct()
                    .ToArray();
            AddNewStates(currentJobs, now);
            return Task.FromResult<IReadOnlyList<DueJob<TJob>>>(
                currentJobs
                    .Where(job => statesByJob[job].IsOver is false && statesByJob[job].DueAt <= now)
                    .OrderBy(job => statesByJob[job].DueAt)
                    .Select(job => new DueJob<TJob>(job, statesByJob[job].FailedTries))
                    .ToArray()
            );
        }
    }

    public Task End(TJob job, CancellationToken cancel = default) => Finish(job, cancel);

    public Task Postpone(TJob job, int failedTries, TimeSpan pause, CancellationToken cancel = default) =>
        ChangeState(
            job,
            _ => new JobState(failedTries, clock.GetUtcNow() + pause, false),
            cancel
        );

    public Task Fail(TJob job, CancellationToken cancel = default) => Finish(job, cancel);

    private Task Finish(TJob job, CancellationToken cancel) =>
        ChangeState(job, state => state with { IsOver = true }, cancel);

    private Task ChangeState(TJob job, Func<JobState, JobState> stateAsNext, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        lock (gate)
        {
            if (statesByJob.ContainsKey(job) is false)
                AddNewStates(jobs, clock.GetUtcNow());
            if (statesByJob.TryGetValue(job, out var state) && state.IsOver is false)
                statesByJob[job] = stateAsNext(state);
        }
        return Task.CompletedTask;
    }

    private void AddNewStates(IEnumerable<TJob> currentJobs, DateTimeOffset now)
    {
        foreach (var job in currentJobs)
            statesByJob.TryAdd(job, new JobState(0, now, false));
    }

    private sealed record JobState(int FailedTries, DateTimeOffset DueAt, bool IsOver);
}
