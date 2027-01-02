using Eluvion.Craft;
using OneOf;
using Replycate;
using Tonga;

namespace Todos.UseCases;

/// <summary>
/// Check that refuses a blank title.
/// </summary>
public sealed class BlankTitle()
    : CraftEnvelope<TodoCreation.Wish, IOptional<OneOf<Created<TodoCreation.SavedTodo>, Unacceptable>>>(
        new ConditionalCraft<TodoCreation.Wish, OneOf<Created<TodoCreation.SavedTodo>, Unacceptable>>(
            wish => string.IsNullOrWhiteSpace(wish.Title),
            _ => new Unacceptable("A todo needs a title.")
        )
    );
