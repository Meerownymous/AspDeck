using Eluvion.UseCase;
using OneOf;
using Replycate;

namespace Todos.UseCases;

/// <summary>
/// Finds a todo by its id.
/// </summary>
public sealed class TodoSearch(ITodos todos)
    : UseCaseEnvelope<Guid, OneOf<TodoSearch.ShownTodo, NoSuch<Guid>>>(id =>
        id
            .Craft(new FoundTodo(todos))
            .Craft(new TodoAsShown())
    )
{
    /// <summary>
    /// What a user sees of one todo.
    /// </summary>
    public sealed record ShownTodo(string Title, bool Done);
}
