using Eluvion.Craft;
using OneOf;
using Replycate;

namespace Todos.UseCases;

/// <summary>
/// Todo with this id, or NoSuch if there is none.
/// </summary>
public sealed class FoundTodo(ITodos todos)
    : CraftEnvelope<Guid, OneOf<Todo, NoSuch<Guid>>>(todos.Search);
