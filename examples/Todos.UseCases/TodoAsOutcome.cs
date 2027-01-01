using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;

namespace Todos.UseCases;

/// <summary>
/// Todo as the outcome of the wish for it.
/// </summary>
public sealed class TodoAsOutcome()
    : CraftEnvelope<Todo, OneOf<Todo, Unacceptable>>(todo => todo);
