using Todos.UseCases;
using Xunit;

namespace Todos.Tests;

public sealed class RamTodosTests
{
    [Fact]
    public async Task ListsOldestFirst()
    {
        var todos = new RamTodos(new Todo(Guid.NewGuid(), "0", false));
        foreach (var number in Enumerable.Range(1, 20))
            await todos.Save(new Todo(Guid.NewGuid(), $"{number}", false));

        Assert.Equal(
            Enumerable.Range(0, 21)
                .Select(number => $"{number}"),
            (await todos.All())
                .Select(todo => todo.Title)
        );
    }

    [Fact]
    public async Task KeepsEachTodoOfRace()
    {
        const int ROUNDS = 20;
        const int RACERS = 16;
        const int TODOS = 50;
        const int SAVED_TODOS = ROUNDS * RACERS * TODOS;
        var todos = new RamTodos();
        for (var round = 0; round < ROUNDS; round++)
        {
            var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            var racers =
                Enumerable.Range(0, RACERS)
                    .Select(async _ =>
                    {
                        await gate.Task;
                        foreach (var number in Enumerable.Range(0, TODOS))
                        {
                            var id = Guid.NewGuid();
                            await todos.Save(new Todo(id, $"{number}", false));
                            await todos.Complete(id);
                        }
                    }).ToArray();
            gate.SetResult();
            await Task.WhenAll(racers);
        }

        Assert.Equal(
            SAVED_TODOS,
            (await todos.All())
                .Count(todo => todo.Done)
        );
    }
}
