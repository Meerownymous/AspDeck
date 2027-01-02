using Eluvion.Craft;
using OneOf;
using Replycate;
using Tonga;

namespace Todos.UseCases;

/// <summary>
/// Check that refuses a blank title.
/// </summary>
public sealed class BlankTitle()
    : CraftEnvelope<NewTodo, IOptional<OneOf<Created<Todo>, Unacceptable>>>(
        new ConditionalCraft<NewTodo, OneOf<Created<Todo>, Unacceptable>>(
            wish => string.IsNullOrWhiteSpace(wish.Title),
            _ => new Unacceptable("A todo needs a title.")
        )
    );
