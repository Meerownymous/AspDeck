using Eluvion.UseCase;
using OneOf;
using Replycate;

namespace Todos.UseCases;

/// <summary>
/// Marks a todo as done.
/// </summary>
public sealed class TodoCompletion(ITodos todos)
    : UseCaseEnvelope<Guid, OneOf<Todo, NoSuch<Guid>>>(id =>
        id.Craft(new CompletedTodo(todos))
    );
