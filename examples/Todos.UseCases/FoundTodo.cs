using Eluvion.Craft;
using OneOf;

namespace Todos.UseCases;

/// <summary>
/// Todo with this id, or NoSuchTodo if there is none.
/// </summary>
public sealed class FoundTodo(ITodos todos)
    : CraftEnvelope<Guid, OneOf<Todo, NoSuchTodo>>(todos.Search);
