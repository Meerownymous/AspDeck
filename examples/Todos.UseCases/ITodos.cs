using OneOf;
using Replycate;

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
    /// Todo with this id, or NoSuch if there is none.
    /// </summary>
    Task<OneOf<Todo, NoSuch<Guid>>> Search(Guid id);

    /// <summary>
    /// Saves a todo.
    /// </summary>
    Task Save(Todo todo);

    /// <summary>
    /// Marks a todo as done, even if it already was, or answers NoSuch if there is none.
    /// </summary>
    Task<OneOf<Done, NoSuch<Guid>>> Complete(Guid id);
}
