using Eluvion.Craft;
using Eluvion.Refusal;
using OneOf;
using Tonga;

namespace Todos.UseCases;

/// <summary>
/// Check that refuses a blank title.
/// </summary>
public sealed class BlankTitle()
    : CraftEnvelope<NewTodo, IOptional<OneOf<Todo, Unacceptable>>>(
        new ConditionalCraft<NewTodo, OneOf<Todo, Unacceptable>>(
            wish => string.IsNullOrWhiteSpace(wish.Title),
            _ => new Unacceptable("A todo needs a title.")
        )
    );
