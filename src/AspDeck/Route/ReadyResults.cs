using System.Collections;

namespace AspDeck.Route;

/// <summary>
/// Results of tasks that are finished already.
/// </summary>
// It throws if a task still runs.
public sealed class ReadyResults<T>(params Task<T>[] tasks) : IEnumerable<T>
{
    public IEnumerator<T> GetEnumerator() =>
        tasks
            .Select(Result)
            .GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    private static T Result(Task<T> task) =>
        task.IsCompleted
            // The task is finished, so this waits for nothing.
            ? task
                .GetAwaiter()
                .GetResult()
            : throw new InvalidOperationException(
                "The logins and policies of an app have to be ready as it starts, and one of them answers later. "
                + "Load it before the app starts."
            );
}
