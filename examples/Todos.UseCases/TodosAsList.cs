using Eluvion.Craft;

namespace Todos.UseCases;

/// <summary>
/// What a user sees of the stored todos in the list.
/// </summary>
public sealed class TodosAsList() : CraftEnvelope<Todo[], AllTodos.ListedTodo[]>(todos =>
    todos
        .Select(todo => new AllTodos.ListedTodo(todo.Id, todo.Title, todo.Done))
        .ToArray()
);
