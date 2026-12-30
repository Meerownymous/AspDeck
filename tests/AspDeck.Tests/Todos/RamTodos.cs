using System.Collections.Concurrent;
using OneOf;

namespace AspDeck.Tests.Todos;

/// <summary>
/// Todos in memory.
/// </summary>
public sealed class RamTodos(params Todo[] todos) : ITodos
{
    private readonly ConcurrentDictionary<Guid, Todo> todosById =
        new(todos.ToDictionary(todo => todo.Id));

    public Todo[] All() => todosById.Values.ToArray();

    public Task<OneOf<Todo, NoSuchTodo>> Search(Guid id, CancellationToken cancel = default) =>
        Task.FromResult<OneOf<Todo, NoSuchTodo>>(
            todosById.TryGetValue(id, out var todo) ? todo : new NoSuchTodo(id)
        );

    public OneOf<Todo, DuplicateTitle> Add(NewTodo todo) =>
        todosById.Values.Any(known => known.Title == todo.Title)
            ? new DuplicateTitle(todo.Title)
            : todosById.GetOrAdd(Guid.NewGuid(), id => new Todo(id, todo.Title));

    public OneOf<Todo, NoSuchTodo> Edit(Guid id, NewTodo todo) =>
        todosById.ContainsKey(id)
            ? todosById[id] = new Todo(id, todo.Title)
            : new NoSuchTodo(id);

    public Task<OneOf<Todo, NoSuchTodo>> Remove(Guid id) =>
        Task.FromResult<OneOf<Todo, NoSuchTodo>>(
            todosById.TryRemove(id, out var todo) ? todo : new NoSuchTodo(id)
        );
}
