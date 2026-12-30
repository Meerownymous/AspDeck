using Eluvion.Craft;
using OneOf;

namespace Todos.UseCases;

/// <summary>
/// Todo with this id, or that it is missing.
/// </summary>
public sealed class FoundTodo(ITodos todos)
    : CraftEnvelope<Guid, OneOf<Todo, NoSuchTodo>>(todos.Search);
