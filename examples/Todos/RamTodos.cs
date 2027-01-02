using OneOf;
using Replycate;
using Todos.UseCases;

namespace Todos;

/// <summary>
/// Todos in memory, the oldest first.
/// </summary>
public sealed class RamTodos(params Todo[] todos) : ITodos
{
    private readonly Lock gate = new();

    private readonly OrderedDictionary<Guid, Todo> todosById =
        new(todos.Select(todo => KeyValuePair.Create(todo.Id, todo)));

    public Task<Todo[]> All()
    {
        lock (gate)
            return Task.FromResult(todosById.Values.ToArray());
    }

    public Task<OneOf<Todo, NoSuch<Guid>>> Search(Guid id)
    {
        lock (gate)
            return Task.FromResult<OneOf<Todo, NoSuch<Guid>>>(
                todosById.TryGetValue(id, out var todo) ? todo : new NoSuch<Guid>(id)
            );
    }

    public Task Save(Todo todo)
    {
        lock (gate)
            todosById[todo.Id] = todo;
        return Task.CompletedTask;
    }

    public Task<OneOf<Done, NoSuch<Guid>>> Complete(Guid id)
    {
        OneOf<Done, NoSuch<Guid>> outcome = new NoSuch<Guid>(id);
        lock (gate)
            if (todosById.TryGetValue(id, out var todo))
            {
                todosById[id] = todo with { Done = true };
                outcome = new Done();
            }
        return Task.FromResult(outcome);
    }
}
