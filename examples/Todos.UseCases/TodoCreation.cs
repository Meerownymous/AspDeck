using Eluvion.Refusal;
using Eluvion.Seed;
using Eluvion.UseCase;
using OneOf;

namespace Todos.UseCases;

/// <summary>
/// Saves a new todo, or refuses a blank title.
/// </summary>
public sealed class TodoCreation(ITodos todos)
    : UseCaseEnvelope<NewTodo, OneOf<Todo, Unacceptable>>(wish =>
        wish
            .VerifiedAgainst(new BlankTitle())
            .Craft(new WishAsTodo())
            .Effect(new InTodos(todos))
            .Craft(new TodoAsOutcome())
    );
