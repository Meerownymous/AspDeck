using Eluvion.Craft;
using OneOf;

namespace Todos.UseCases;

/// <summary>
/// Blank title, refused.
/// </summary>
public sealed class BlankTitle()
    : CaseEnvelope<NewTodo, OneOf<Todo, RefusedTitle>>(
        wish => string.IsNullOrWhiteSpace(wish.Title),
        wish => new RefusedTitle(wish.Title)
    );
