using Eluvion.Craft;

namespace Todos.UseCases;

/// <summary>
/// Open todo with the wished title.
/// </summary>
public sealed class WishAsTodo() : CraftEnvelope<TodoCreation.Wish, Todo>(wish =>
    new Todo(Guid.NewGuid(), wish.Title, false)
);
