using OneOf;

namespace Todos.UseCases;

/// <summary>
/// Storage of todos.
/// </summary>
public interface ITodos
{
    /// <summary>
    /// Every saved todo.
    /// </summary>
    Task<Todo[]> All();

    /// <summary>
    /// Todo with this id, or that it is missing.
    /// </summary>
    Task<OneOf<Todo, NoSuchTodo>> Search(Guid id);

    /// <summary>
    /// Saves a todo.
    /// </summary>
    Task Save(Todo todo);

    /// <summary>
    /// Todo marked as done, even if it was already, or that it is missing.
    /// </summary>
    Task<OneOf<Todo, NoSuchTodo>> Complete(Guid id);
}
