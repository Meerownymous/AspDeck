using Eluvion.Craft;
using OneOf;

namespace Todos.UseCases;

/// <summary>
/// Todo marked as done, or that it is missing.
/// </summary>
public sealed class CompletedTodo(ITodos todos)
    : CraftEnvelope<Guid, OneOf<Todo, NoSuchTodo>>(todos.Complete);
