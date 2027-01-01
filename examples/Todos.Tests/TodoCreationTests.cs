using Eluvion.Refusal;
using Eluvion.UseCase;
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
                .Yield(new NewTodo(" "))
        );

    [Fact]
    public async Task SavesNoRefusedTodo()
    {
        var todos = new RamTodos();
        await new TodoCreation(todos)
            .Yield(new NewTodo(" "));

        Assert.Empty(await todos.All());
    }
}
