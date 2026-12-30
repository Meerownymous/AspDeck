using Eluvion.UseCase;
using OneOf;

namespace Todos.UseCases;

/// <summary>
/// Finds a todo by its id.
/// </summary>
public sealed class TodoSearch(ITodos todos)
    : UseCaseEnvelope<Guid, OneOf<Todo, NoSuchTodo>>(id =>
        id.Craft(new FoundTodo(todos))
    );
