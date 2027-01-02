using Eluvion.Craft;
using OneOf;
using Replycate;

namespace Todos.UseCases;

/// <summary>
/// What a user sees of a stored todo.
/// </summary>
public sealed class TodoAsShown()
    : CraftEnvelope<OneOf<Todo, NoSuch<Guid>>, OneOf<TodoSearch.ShownTodo, NoSuch<Guid>>>(found =>
        found.MapT0(todo => new TodoSearch.ShownTodo(todo.Title, todo.Done))
    );
