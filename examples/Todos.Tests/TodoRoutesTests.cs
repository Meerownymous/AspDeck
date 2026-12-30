using System.Net;
using AspDeck.Testing;
using Todos.UseCases;
using Xunit;

namespace Todos.Tests;

public sealed class TodoRoutesTests
{
    [Fact]
    public async Task ListsTodos() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $$"""[{"id":"{{Guid.Empty}}","title":"Buy tea","done":false}]"""),
            await new TodoAnswers(
                new RamTodos(
                    new Todo(Guid.Empty, "Buy tea", false)
                )
            ).Answer("/todos")
        );

    [Fact]
    public async Task ShowsTodo() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $$"""{"id":"{{Guid.Empty}}","title":"Buy tea","done":false}"""),
            await new TodoAnswers(
                new RamTodos(
                    new Todo(Guid.Empty, "Buy tea", false)
                )
            ).Answer($"/todos/{Guid.Empty}")
        );

    [Fact]
    public async Task MissesTodo() =>
        Assert.Equal(
            new Answer(HttpStatusCode.NotFound, ""),
            await new TodoAnswers(new RamTodos())
                .Answer($"/todos/{Guid.Empty}")
        );

    [Fact]
    public async Task RefusesUnreadableId() =>
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await new TodoAnswers(new RamTodos())
                    .Answer("/todos/tea")
            ).Status
        );

    [Fact]
    public async Task CreatesTodo()
    {
        var todos = new RamTodos();
        var answer =
            await new TodoAnswers(todos)
                .Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/todos")
                    {
                        Content = new StringContent("""{"title":"Buy tea"}""", null, "application/json")
                    }
                );

        Assert.Equal(
            new Answer(
                HttpStatusCode.Created,
                $$"""{"id":"{{(await todos.All())[0].Id}}","title":"Buy tea","done":false}"""
            ),
            answer
        );
    }

    [Fact]
    public async Task RefusesMissingTitle() =>
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await new TodoAnswers(new RamTodos())
                    .Answer(
                        new HttpRequestMessage(HttpMethod.Post, "/todos")
                        {
                            Content = new StringContent("{}", null, "application/json")
                        }
                    )
            ).Status
        );

    [Fact]
    public async Task RefusesBlankTitle() =>
        Assert.Equal(
            new Answer(HttpStatusCode.UnprocessableEntity, """{"title":" "}"""),
            await new TodoAnswers(new RamTodos())
                .Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/todos")
                    {
                        Content = new StringContent("""{"title":" "}""", null, "application/json")
                    }
                )
        );

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task CompletesTodo(bool done) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $$"""{"id":"{{Guid.Empty}}","title":"Buy tea","done":true}"""),
            await new TodoAnswers(
                new RamTodos(
                    new Todo(Guid.Empty, "Buy tea", done)
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, $"/todos/{Guid.Empty}/done")
            )
        );

    [Theory]
    [InlineData("00000000-0000-0000-0000-000000000000", HttpStatusCode.NotFound)]
    [InlineData("tea", HttpStatusCode.BadRequest)]
    public async Task RefusesCompletion(string id, HttpStatusCode status) =>
        Assert.Equal(
            status,
            (
                await new TodoAnswers(new RamTodos())
                    .Answer(
                        new HttpRequestMessage(HttpMethod.Post, $"/todos/{id}/done")
                    )
            ).Status
        );
}
