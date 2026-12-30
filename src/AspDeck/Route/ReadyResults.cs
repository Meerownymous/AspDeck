using System.Collections;

namespace AspDeck.Route;

/// <summary>
/// Results of tasks that have already finished.
/// </summary>
// It throws if a task is still running.
public sealed class ReadyResults<T>(params Task<T>[] tasks) : IEnumerable<T>
{
    public IEnumerator<T> GetEnumerator() =>
        tasks
            .Select(Result)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static T Result(Task<T> task) =>
        task.IsCompleted
            ? task
                .GetAwaiter()
                .GetResult()
            : throw new InvalidOperationException(
                "The logins and policies of an app have to be ready as it starts, and one of them answers later. "
                + "Load it before the app starts."
            );
}
