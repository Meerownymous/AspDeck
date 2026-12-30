namespace AspDeck.Tests.Job;

/// <summary>
/// Backlog with one due job that notes the job's first outcome as a text.
/// </summary>
public sealed class OutcomeNotingBacklog<TJob>(
    DueJob<TJob> dueJob,
    TaskCompletionSource<string> outcome
) : IBacklog<TJob>
{
    public Task<IReadOnlyList<DueJob<TJob>>> DueJobs(CancellationToken cancel = default) =>
        Task.FromResult<IReadOnlyList<DueJob<TJob>>>(outcome.Task.IsCompleted ? [] : [dueJob]);

    public Task End(TJob job, CancellationToken cancel = default) => Note("ended");

    public Task Postpone(TJob job, int failedTries, TimeSpan pause, CancellationToken cancel = default) =>
        Note($"{failedTries} failed, next after {pause}");

    public Task Fail(TJob job, CancellationToken cancel = default) => Note("failed");

    private Task Note(string text)
    {
        outcome.TrySetResult(text);
        return Task.CompletedTask;
    }
}
