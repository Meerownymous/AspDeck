namespace AspDeck.Route;

/// <summary>
/// Smarts for a task.
/// </summary>
public static class TaskSmarts
{
    /// <summary>
    /// Result of a finished task.
    /// </summary>
    // It throws if the task still runs.
    public static T ReadyResult<T>(this Task<T> task) =>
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
