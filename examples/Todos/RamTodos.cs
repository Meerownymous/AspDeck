using OneOf;
using Todos.UseCases;

namespace Todos;

/// <summary>
/// Todos in memory, the oldest first.
/// </summary>
public sealed class RamTodos(params Todo[] todos) : ITodos
{
    private readonly Lock gate = new();

    private readonly OrderedDictionary<Guid, Todo> todosById =
        new(
            todos.Select(todo => KeyValuePair.Create(todo.Id, todo))
        );

    public Task<Todo[]> All()
    {
        lock (gate)
            return Task.FromResult(todosById.Values.ToArray());
    }

    public Task<OneOf<Todo, NoSuchTodo>> Search(Guid id)
    {
        lock (gate)
            return Task.FromResult<OneOf<Todo, NoSuchTodo>>(
                todosById.TryGetValue(id, out var todo) ? todo : new NoSuchTodo(id)
            );
    }

    public Task Save(Todo todo)
    {
        lock (gate)
            todosById[todo.Id] = todo;
        return Task.CompletedTask;
    }

    public Task<OneOf<Todo, NoSuchTodo>> Complete(Guid id)
    {
        lock (gate)
            return Task.FromResult<OneOf<Todo, NoSuchTodo>>(
                todosById.TryGetValue(id, out var todo)
                    ? todosById[id] = todo with { Done = true }
                    : new NoSuchTodo(id)
            );
    }
}
