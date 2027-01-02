using Eluvion.UseCase;

namespace Todos.UseCases;

/// <summary>
/// Lists every todo, the oldest first.
/// </summary>
public sealed class AllTodos(ITodos todos)
    : UseCaseEnvelope<AllTodos.ListedTodo[]>(start =>
        start
            .Craft(new SavedTodos(todos))
            .Craft(new TodosAsList())
    )
{
    /// <summary>
    /// Todo in the list, with the id that opens it.
    /// </summary>
    public sealed record ListedTodo(Guid Id, string Title, bool Done);
}
