using System.Net;
using AspDeck.CaseAnswer;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Rules;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class RespondingHttpAnswerTests
{
    [Theory]
    [InlineData(2, HttpStatusCode.Created)]
    [InlineData(0, HttpStatusCode.UnprocessableEntity)]
    public async Task AnswersByOutcome(int count, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/orders",
                                new Ordering(new RamOrders())
                                    .Taking(new JsonBody<NewOrder>())
                                    .Responding(new Created(), new Unprocessable())
                            )
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                    {
                        Content = new StringContent($$"""{"item":"Green tea","count":{{count}}}""", null, "application/json")
                    }
                )
            ).Status
        );

    [Theory]
    [InlineData("4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001", HttpStatusCode.OK, """{"id":"4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001","item":"Green tea","count":2}""")]
    [InlineData("4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0002", HttpStatusCode.NotFound, "")]
    public async Task AnswersByIdOfPath(string id, HttpStatusCode status, string body) =>
        Assert.Equal(
            new Answer(status, body),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/orders/{id}",
                            new OrderSearch(
                                new RamOrders(
                                    new Order(
                                        Guid.Parse("4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001"),
                                        "Green tea",
                                        2
                                    )
                                )
                            ).Taking(new RouteValue<Guid>("id"))
                                .Responding(new Ok(), new NotFound())
                        )
                    )
                )
            ).Answer($"/orders/{id}")
        );

    [Theory]
    [InlineData("/one/0", HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/two/0", HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/two/1", HttpStatusCode.NotFound, "")]
    [InlineData("/three/0", HttpStatusCode.Created, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/three/1", HttpStatusCode.UnprocessableEntity, """{"count":0}""")]
    [InlineData("/three/2", HttpStatusCode.Conflict, "")]
    [InlineData("/four/0", HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/four/1", HttpStatusCode.UnprocessableEntity, """{"count":0}""")]
    [InlineData("/four/2", HttpStatusCode.Conflict, "")]
    [InlineData("/four/3", HttpStatusCode.NotFound, "")]
    [InlineData("/five/0", HttpStatusCode.Created, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/five/1", HttpStatusCode.UnprocessableEntity, """{"count":0}""")]
    [InlineData("/five/2", HttpStatusCode.Conflict, "")]
    [InlineData("/five/3", HttpStatusCode.NotFound, "")]
    [InlineData("/five/4", HttpStatusCode.NoContent, "")]
    [InlineData("/six/0", HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/six/1", HttpStatusCode.UnprocessableEntity, """{"count":0}""")]
    [InlineData("/six/2", HttpStatusCode.Conflict, "")]
    [InlineData("/six/3", HttpStatusCode.NotFound, "")]
    [InlineData("/six/4", HttpStatusCode.Created, "7")]
    [InlineData("/six/5", HttpStatusCode.Gone, "")]
    public async Task AnswersEachOutcome(string path, HttpStatusCode status, string body) =>
        Assert.Equal(
            new Answer(status, body),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new CaseAnswerRoutes())
                )
            ).Answer(path)
        );

    [Theory]
    [InlineData("/one/{position}", "200 Order", "400 Void")]
    [InlineData("/two/{position}", "200 Order", "400 Void", "404 Void")]
    [InlineData("/three/{position}", "201 Order", "400 Void", "409 Void", "422 RefusedCount")]
    [InlineData("/four/{position}", "200 Order", "400 Void", "404 Void", "409 Void", "422 RefusedCount")]
    [InlineData("/five/{position}", "201 Order", "204 Void", "400 Void", "404 Void", "409 Void", "422 RefusedCount")]
    [InlineData("/six/{position}", "200 Order", "201 Int32", "400 Void", "404 Void", "409 Void", "410 Void", "422 RefusedCount")]
    public async Task ListsStatusesByNumberOfOutcomes(string path, params string[] expected)
    {
        using var app =
            new TestedApp(
                new Routes(new CaseAnswerRoutes())
            );
        await app.StartAsync();

        Assert.Equal(
            expected,
            app.Services
                .GetRequiredService<EndpointDataSource>()
                .Endpoints
                .OfType<RouteEndpoint>()
                .Where(endpoint => endpoint.RoutePattern.RawText == path)
                .SelectMany(endpoint => endpoint.Metadata.OfType<IProducesResponseTypeMetadata>())
                .Select(answer => $"{answer.StatusCode} {answer.Type?.Name}")
                .Order()
        );
    }

    [Theory]
    [InlineData("201", """{"description":"Created","content":{"application/json":{"schema":{"$ref":"#/components/schemas/Order"}}}}""")]
    [InlineData("409", """{"description":"Conflict"}""")]
    public async Task DescribesOutcome(string status, string expected) =>
        Assert.Equal(
            expected,
            (
                await new DescriptionAnswers(
                    new Post("/orders",
                        new Ordering(new RamOrders())
                            .Taking(new JsonBody<NewOrder>())
                            .Responding(new Created(), new Conflict())
                    ),
                    "paths",
                    "/orders",
                    "post",
                    "responses",
                    status
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [InlineData("Order", "new Ok()")]
    [InlineData("OneOf<Order, string>", "new Ok(), new Ok()")]
    [InlineData("OneOf<Order, string, int>", "new Ok(), new Ok(), new Ok()")]
    [InlineData("OneOf<Order, string, int, bool>", "new Ok(), new Ok(), new Ok(), new Ok()")]
    [InlineData("OneOf<Order, string, int, bool, long>", "new Ok(), new Ok(), new Ok(), new Ok(), new Ok()")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", "new Ok(), new Ok(), new Ok(), new Ok(), new Ok(), new Ok()")]
    public void TakesAnswerForEachOutcome(string outcome, string answers) =>
        Assert.Empty(
            new CompilerErrors(
                new OrderingCode(
                    $"new OutcomeAtPosition<{outcome}>().Taking(new RouteValue<int>(\"position\")).Responding({answers})"
                )
            )
        );

    [Theory]
    [InlineData("Order", 0, "CS1501")]
    [InlineData("Order", 2, "CS0411")]
    [InlineData("OneOf<Order>", 1, "CS0619")]
    [InlineData("OneOf<Order, string>", 1, "CS0619")]
    [InlineData("OneOf<Order, string>", 3, "CS0411")]
    [InlineData("OneOf<Order, string, int>", 1, "CS0619")]
    [InlineData("OneOf<Order, string, int>", 2, "CS0411")]
    [InlineData("OneOf<Order, string, int>", 4, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool>", 1, "CS0619")]
    [InlineData("OneOf<Order, string, int, bool>", 3, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool>", 5, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool, long>", 1, "CS0619")]
    [InlineData("OneOf<Order, string, int, bool, long>", 4, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool, long>", 6, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", 1, "CS0619")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", 5, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", 7, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool, long, char, byte>", 1, "CS0619")]
    [InlineData("OneOf<Order, string, int, bool, long, char, byte>", 7, "CS0411")]
    public void RefusesOtherNumberOfAnswers(string outcome, int count, string error) =>
        Assert.Equal(
            [error],
            new CompilerErrors(
                new OrderingCode(
                    $"""
                    new OutcomeAtPosition<{outcome}>()
                        .Taking(new RouteValue<int>("position"))
                        .Responding({string.Join(", ", Enumerable.Repeat("new Ok()", count))})
                    """
                )
            )
        );

    [Theory]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(new Gone())", "CS0619")]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding((ICaseAnswer)new Ok())", "CS0619")]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(order => TypedResults.Created(\"/orders\", order), new Unprocessable())", "CS1660")]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(new Created(), TypedResults.UnprocessableEntity)", "CS1503")]
    [InlineData("new Ordering(orders).Responding(new Created(), new Unprocessable())", "CS0411")]
    [InlineData("new JsonBody<OneOf<Order, RefusedCount>>().Responding(new Created(), new Unprocessable())", "CS0411")]
    public void RefusesMistakeAtCompileTime(string answer, string error) =>
        Assert.Equal(
            [error],
            new CompilerErrors(new OrderingCode(answer))
        );
}
