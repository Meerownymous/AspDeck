using Eluvion.Craft;
using OneOf;
using Replycate;

namespace Todos.UseCases;

/// <summary>
/// Done for a todo that is marked as done, or NoSuch if there is none.
/// </summary>
public sealed class CompletedTodo(ITodos todos)
    : CraftEnvelope<Guid, OneOf<Done, NoSuch<Guid>>>(todos.Complete);
