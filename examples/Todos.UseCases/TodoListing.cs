namespace Todos.UseCases;

/// <summary>
/// Every todo, read anew each time.
/// </summary>
public sealed class TodoListing(ITodos todos)
    : IAsyncEnumerable<Todo>
{
    public async IAsyncEnumerator<Todo> GetAsyncEnumerator(
        CancellationToken cancel = default
    )
    {
        foreach (var todo in await todos.All())
            yield return todo;
    }
}
