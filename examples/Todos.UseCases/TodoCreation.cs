using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;
using Replycate;

namespace Todos.UseCases;

/// <summary>
/// Saves a new todo, or refuses a blank title.
/// </summary>
public sealed class TodoCreation(ITodos todos)
    : UseCaseEnvelope<TodoCreation.Wish, OneOf<Created<TodoCreation.SavedTodo>, Unacceptable>>(wish =>
        wish
            .VerifiedAgainst(new BlankTitle())
            .Craft(new WishAsTodo())
            .Effect(new InTodos(todos))
            .Craft(new TodoAsSaved())
    )
{
    /// <summary>
    /// Wish for a todo with this title.
    /// </summary>
    public sealed record Wish(string Title);

    /// <summary>
    /// Id of the new todo.
    /// </summary>
    public sealed record SavedTodo(Guid Id);
}
