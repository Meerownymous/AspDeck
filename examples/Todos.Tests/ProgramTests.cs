using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Todos.UseCases;
using Xunit;

namespace Todos.Tests;

public sealed class ProgramTests
{
    [Fact]
    public async Task BeginsWithoutTodo()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();

        Assert.Equal(
            "[]",
            await client.GetStringAsync("/todos")
        );
    }

    [Fact]
    public async Task ListsTodo()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        using var creation = await client.PostAsJsonAsync("/todos", new TodoCreation.Wish("Buy tea"));
        var todo = await creation.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            $$"""[{"id":"{{todo.GetProperty("id")}}","title":"Buy tea","done":false}]""",
            await client.GetStringAsync("/todos")
        );
    }

    [Fact]
    public async Task ShowsTodo()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        using var creation = await client.PostAsJsonAsync("/todos", new TodoCreation.Wish("Buy tea"));
        var todo = await creation.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            """{"title":"Buy tea","done":false}""",
            await client.GetStringAsync($"/todos/{todo.GetProperty("id")}")
        );
    }

    [Theory]
    [InlineData("""{"title":"Buy tea"}""", HttpStatusCode.Created)]
    [InlineData("{}", HttpStatusCode.BadRequest)]
    public async Task AnswersByTitle(string wish, HttpStatusCode status)
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        using var response =
            await client.PostAsync(
                "/todos",
                new StringContent(wish, null, "application/json")
            );

        Assert.Equal(status, response.StatusCode);
    }

    [Fact]
    public async Task ExplainsRefusedTitle()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        using var response = await client.PostAsJsonAsync("/todos", new TodoCreation.Wish(" "));

        Assert.Equal(
            (HttpStatusCode.UnprocessableEntity, "A todo needs a title."),
            (response.StatusCode, await response.Content.ReadAsStringAsync())
        );
    }

    [Fact]
    public async Task NamesIdThatNoTodoHas()
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        using var response = await client.GetAsync("/todos/00000000-0000-0000-0000-000000000000");

        Assert.Equal(
            (HttpStatusCode.NotFound, "\"00000000-0000-0000-0000-000000000000\""),
            (response.StatusCode, await response.Content.ReadAsStringAsync())
        );
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task CompletesTodo(int clicks)
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        using var creation = await client.PostAsJsonAsync("/todos", new TodoCreation.Wish("Buy tea"));
        var todo = await creation.Content.ReadFromJsonAsync<JsonElement>();
        var status = HttpStatusCode.Unused;
        for (var click = 0; click < clicks; click++)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, $"/todos/{todo.GetProperty("id")}/done");
            using var response = await client.SendAsync(request);
            status = response.StatusCode;
        }

        Assert.Equal(
            (HttpStatusCode.OK, $$"""[{"id":"{{todo.GetProperty("id")}}","title":"Buy tea","done":true}]"""),
            (status, await client.GetStringAsync("/todos"))
        );
    }

    [Theory]
    [InlineData("GET", "/todos/00000000-0000-0000-0000-000000000000", HttpStatusCode.NotFound)]
    [InlineData("GET", "/todos/tea", HttpStatusCode.BadRequest)]
    [InlineData("POST", "/todos/00000000-0000-0000-0000-000000000000/done", HttpStatusCode.NotFound)]
    [InlineData("POST", "/todos/tea/done", HttpStatusCode.BadRequest)]
    public async Task RefusesUnusableId(string method, string path, HttpStatusCode status)
    {
        await using var app = new WebApplicationFactory<Program>();
        using var client = app.CreateClient();
        using var request = new HttpRequestMessage(new HttpMethod(method), path);
        using var response = await client.SendAsync(request);

        Assert.Equal(status, response.StatusCode);
    }
}
