using System.Net;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Host;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Rules;
using AspDeck.Tests.Todos;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class SizeLimitedBodyTests
{
    [Theory]
    [InlineData(15, false, HttpStatusCode.OK)]
    [InlineData(14, false, HttpStatusCode.RequestEntityTooLarge)]
    [InlineData(40, true, HttpStatusCode.OK)]
    [InlineData(14, true, HttpStatusCode.RequestEntityTooLarge)]
    public async Task RefuseLargerBody(int maxBytes, bool isChunked, HttpStatusCode expected)
    {
        var request =
            new HttpRequestMessage(HttpMethod.Post, "/todos")
            {
                Content = new StringContent("""{"title":"Tea"}""", null, "application/json")
            };
        request.Headers.TransferEncodingChunked = isChunked;

        Assert.Equal(
            expected,
            (
                await new ServerAnswers(
                    new Routes(
                        new Post("/todos")
                            .Taking(
                                new JsonBody<NewTodo>()
                                    .SizeLimited(maxBytes)
                            ).Responding(todo => todo, new Ok200())
                    )
                ).Answer(request)
            ).Status
        );
    }

    [Theory]
    [InlineData(14, 100)]
    [InlineData(100, 14)]
    public async Task CountsSmallestLimit(int innerBytes, int outerBytes) =>
        Assert.Equal(
            HttpStatusCode.RequestEntityTooLarge,
            (
                await new ServerAnswers(
                    new Routes(
                        new Post("/todos")
                            .Taking(
                                new SizeLimitedBody<NewTodo>(
                                    outerBytes,
                                    new JsonBody<NewTodo>()
                                        .SizeLimited(innerBytes)
                                )
                            ).Responding(todo => todo, new Ok200())
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/todos")
                    {
                        Content = new StringContent("""{"title":"Tea"}""", null, "application/json")
                    }
                )
            ).Status
        );

    [Fact]
    public async Task LeavesOtherRouteUnlimited() =>
        Assert.Equal(
            HttpStatusCode.OK,
            (
                await new ServerAnswers(
                    new Routes(
                        new Post("/todos")
                            .Taking(
                                new JsonBody<NewTodo>()
                                    .SizeLimited(15)
                            ).Responding(todo => todo, new Ok200()),
                        new Post("/notes")
                            .Taking(new JsonBody<NewTodo>())
                            .Responding(note => note, new Ok200())
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/notes")
                    {
                        Content = new StringContent("""{"title":"Buy green tea"}""", null, "application/json")
                    }
                )
            ).Status
        );

    [Theory]
    [InlineData("400")]
    [InlineData("413")]
    public async Task ListsRefusalInDescription(string status) =>
        Assert.StartsWith(
            """{"description":""",
            (
                await new DescriptionAnswers(
                    new Post("/todos")
                        .Taking(
                            new JsonBody<NewTodo>()
                                .SizeLimited(15)
                        ).Responding(todo => todo, new Created201()),
                    "paths",
                    "/todos",
                    "post",
                    "responses",
                    status
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public async Task RefusesUselessLimitBeforeStart(int maxBytes)
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/todos")
                        .Taking(
                            new JsonBody<NewTodo>()
                                .SizeLimited(maxBytes)
                        ).Responding(todo => todo, new Ok200())
                )
            );

        Assert.Contains(
            $"allows {maxBytes} bytes. It needs one byte at least.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Theory]
    [InlineData("new JsonBody<int>().SizeLimited(5)", "")]
    [InlineData("new RouteValue<int>(\"id\").SizeLimited(5)", "CS1061")]
    public void LimitOnlyBodyAtCompileTime(string value, string error) =>
        Assert.Equal(
            error,
            string.Join(
                ',',
                new CompilerErrors(
                    new MethodRouteCode(value, "int Work(int count)", "new Ok200()")
                )
            )
        );
}
