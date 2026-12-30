using System.Net;
using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Todos;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class RouteValueTests
{
    [Theory]
    [InlineData("id", "4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001")]
    [InlineData("id", "7")]
    [InlineData("count", "7")]
    [InlineData("count", "1.5")]
    [InlineData("count", "99999999999")]
    [InlineData("price", "1.5")]
    [InlineData("price", "1,5")]
    [InlineData("price", "tea")]
    [InlineData("day", "2026-12-29")]
    [InlineData("day", "29.12.2026")]
    [InlineData("time", "2026-12-29T10:00:00")]
    [InlineData("time", "2026-12-29T10:00:00Z")]
    [InlineData("time", "2026-12-29T10:00:00%2B05:00")]
    [InlineData("moment", "2026-12-29T10:00:00")]
    [InlineData("moment", "2026-12-29T10:00:00%2B05:00")]
    [InlineData("name", "Red%20Rose")]
    [InlineData("name", "tea%2Fgreen")]
    [InlineData("name", "50%25")]
    [InlineData("name", "a+b")]
    [InlineData("name", "%E2%82%AC")]
    [InlineData("name", "")]
    public async Task AnswersAsFunctionWithParameter(string kind, string text)
    {
        var expected =
            await new HostAnswers(
                new TestedApp(
                    new Routes(new EchoRoutes())
                )
            ).Answer($"/function/{kind}/{text}");

        Assert.Equal(
            expected,
            await new HostAnswers(
                new TestedApp(
                    new Routes(new EchoRoutes())
                )
            ).Answer($"/method/{kind}/{text}")
        );
    }

    [Theory]
    [InlineData("id", "4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001", HttpStatusCode.OK)]
    [InlineData("id", "tea", HttpStatusCode.BadRequest)]
    [InlineData("count", "7", HttpStatusCode.OK)]
    [InlineData("count", "tea", HttpStatusCode.BadRequest)]
    [InlineData("time", "2026-12-29", HttpStatusCode.OK)]
    [InlineData("time", "tea", HttpStatusCode.BadRequest)]
    [InlineData("name", "tea", HttpStatusCode.OK)]
    [InlineData("name", "", HttpStatusCode.BadRequest)]
    public async Task RefusesWhatItCannotRead(string kind, string text, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(new EchoRoutes())
                    )
                ).Answer($"/method/{kind}/{text}")
            ).Status
        );

    [Fact]
    public async Task ReadsTimeWithoutZoneAsUtc() =>
        Assert.Equal(
            "\"2026-12-29T10:00:00+00:00\"",
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(new EchoRoutes())
                    )
                ).Answer("/method/moment/2026-12-29T10:00:00")
            ).Body
        );

    [Fact]
    public async Task RefusesPathWithoutPlaceholderBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new RouteGroup("/lists/{list}",
                        new Get("/todos")
                            .Taking(new RouteValue<Guid>("id"))
                            .Responding(id => id, new Ok())
                    )
                )
            );

        Assert.Equal(
            "The route GET /lists/{list}/todos cannot be built. Its path has no placeholder {id}.",
            (await Assert.ThrowsAsync<InvalidOperationException>(() => app.StartAsync())).Message
        );
    }

    [Fact]
    public async Task TakesPlaceholderOfGroup() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new RouteGroup("/lists/{list}",
                            new Get("/todos")
                                .Taking(new RouteValue<int>("LIST"))
                                .Responding(list => list, new Ok())
                        )
                    )
                )
            ).Answer("/lists/7/todos")
        );

    [Fact]
    public async Task LeavesValuesOfPathAsTheyAre() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"value=5, id=7\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/todos/{value}/{id}")
                            .Taking(new RouteValue<int>("id"), new RouteValue<int>("value"))
                            .Responding((id, value) => $"value={value}, id={id}", new Ok())
                    )
                )
            ).Answer("/todos/5/7")
        );

    [Fact]
    public async Task DescribesParameter() =>
        Assert.Equal(
            """[{"name":"id","in":"path","required":true,"schema":{"type":"string","format":"uuid"}}]""",
            (
                await new DescriptionAnswers(
                    new Get("/todos/{id}")
                        .Taking(new RouteValue<Guid>("id"))
                        .Responding(id => id, new Ok()),
                    "paths",
                    "/todos/{id}",
                    "get",
                    "parameters"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public async Task LeavesDescriptionOfRefusedBody() =>
        Assert.Equal(
            """
            {"description":"Bad Request","content":{"application/problem\u002Bjson":{"schema":{"$ref":"#/components/schemas/HttpValidationProblemDetails"}}}}
            """,
            (
                await new DescriptionAnswers(
                    new Put("/todos/{id}")
                        .Taking(new JsonBody<NewTodo>(), new RouteValue<Guid>("id"))
                        .Responding((_, id) => id, new Ok()),
                    "paths",
                    "/todos/{id}",
                    "put",
                    "responses",
                    "400"
                ).Answer("/openapi.json")
            ).Body
        );
}
