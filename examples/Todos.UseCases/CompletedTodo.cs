using Eluvion.Craft;
using OneOf;

namespace Todos.UseCases;

/// <summary>
/// Todo marked as done, or NoSuchTodo if there is none.
/// </summary>
public sealed class CompletedTodo(ITodos todos)
    : CraftEnvelope<Guid, OneOf<Todo, NoSuchTodo>>(todos.Complete);
