using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;

namespace Todos.UseCases;

/// <summary>
/// Todo marked as done, or NoSuch if there is none.
/// </summary>
public sealed class CompletedTodo(ITodos todos)
    : CraftEnvelope<Guid, OneOf<Todo, NoSuch<Guid>>>(todos.Complete);
