using Eluvion.Craft;

namespace Todos.UseCases;

/// <summary>
/// Every saved todo.
/// </summary>
public sealed class SavedTodos(ITodos todos) : CraftEnvelope<ValueTuple, Todo[]>(_ => todos.All());
