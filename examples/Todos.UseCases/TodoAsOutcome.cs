using Eluvion.Craft;
using OneOf;
using Replycate;

namespace Todos.UseCases;

/// <summary>
/// Todo as the outcome of the wish for it.
/// </summary>
public sealed class TodoAsOutcome()
    : CraftEnvelope<Todo, OneOf<Created<Todo>, Unacceptable>>(todo =>
        new Created<Todo>(todo)
    );
