using OneOf;

namespace AspDeck.Tests.Todos;

/// <summary>
/// Todos of an app.
/// </summary>
public interface ITodos
{
    /// <summary>
    /// Every todo.
    /// </summary>
    Todo[] All();

    /// <summary>
    /// The todo, or the reason why there is none.
    /// </summary>
    Task<OneOf<Todo, NoSuchTodo>> Search(Guid id, CancellationToken cancel = default);

    /// <summary>
    /// Adds a todo and gives it back, or refuses its title.
    /// </summary>
    OneOf<Todo, DuplicateTitle> Add(NewTodo todo);

    /// <summary>
    /// Changes a todo and gives it back, or says that it doesn't exist.
    /// </summary>
    OneOf<Todo, NoSuchTodo> Edit(Guid id, NewTodo todo);

    /// <summary>
    /// Removes a todo and gives it back, or says that it doesn't exist.
    /// </summary>
    Task<OneOf<Todo, NoSuchTodo>> Remove(Guid id);
}
