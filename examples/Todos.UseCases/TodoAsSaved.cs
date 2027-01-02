using Eluvion.Craft;
using OneOf;
using Replycate;

namespace Todos.UseCases;

/// <summary>
/// Id of a saved todo, as the outcome of the wish for it.
/// </summary>
public sealed class TodoAsSaved()
    : CraftEnvelope<Todo, OneOf<Created<TodoCreation.SavedTodo>, Unacceptable>>(todo =>
        new Created<TodoCreation.SavedTodo>(new TodoCreation.SavedTodo(todo.Id))
    );
