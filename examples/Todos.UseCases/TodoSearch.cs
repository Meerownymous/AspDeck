using Eluvion.Refusal;
using Eluvion.UseCase;
using OneOf;

namespace Todos.UseCases;

/// <summary>
/// Finds a todo by its id.
/// </summary>
public sealed class TodoSearch(ITodos todos)
    : UseCaseEnvelope<Guid, OneOf<Todo, NoSuch<Guid>>>(id =>
        id.Craft(new FoundTodo(todos))
    );
