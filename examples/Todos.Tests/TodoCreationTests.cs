using Eluvion.UseCase;
using Replycate;
using Todos.UseCases;
using Xunit;

namespace Todos.Tests;

public sealed class TodoCreationTests
{
    [Fact]
    public async Task RefusesBlankTitleWithoutServer() =>
        Assert.Equal(
            new Unacceptable("A todo needs a title."),
            await new TodoCreation(new RamTodos())
                .Yield(new TodoCreation.Wish(" "))
        );

    [Fact]
    public async Task SavesNoRefusedTodo()
    {
        var todos = new RamTodos();
        await new TodoCreation(todos)
            .Yield(new TodoCreation.Wish(" "));

        Assert.Empty(await todos.All());
    }
}
