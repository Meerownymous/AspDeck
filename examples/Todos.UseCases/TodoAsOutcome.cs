using Eluvion.Craft;
using OneOf;

namespace Todos.UseCases;

/// <summary>
/// Todo as the outcome of its wish.
/// </summary>
public sealed class TodoAsOutcome()
    : CraftEnvelope<Todo, OneOf<Todo, RefusedTitle>>(todo => todo);
