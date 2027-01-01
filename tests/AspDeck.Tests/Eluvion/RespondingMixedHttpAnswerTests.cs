using System.Net;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Rules;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class RespondingMixedHttpAnswerTests
{
    [Theory]
    [InlineData("/two/0", HttpStatusCode.Created, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/two/1", HttpStatusCode.NotFound, "")]
    [InlineData("/three/0", HttpStatusCode.Created, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/three/1", HttpStatusCode.UnprocessableEntity, """{"count":0}""")]
    [InlineData("/three/2", HttpStatusCode.Conflict, "")]
    [InlineData("/four/0", HttpStatusCode.Created, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/four/1", HttpStatusCode.UnprocessableEntity, """{"count":0}""")]
    [InlineData("/four/2", HttpStatusCode.Conflict, "")]
    [InlineData("/four/3", HttpStatusCode.NotFound, "")]
    [InlineData("/five/0", HttpStatusCode.Created, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/five/1", HttpStatusCode.UnprocessableEntity, """{"count":0}""")]
    [InlineData("/five/2", HttpStatusCode.Conflict, "")]
    [InlineData("/five/3", HttpStatusCode.NotFound, "")]
    [InlineData("/five/4", HttpStatusCode.NoContent, "")]
    [InlineData("/six/0", HttpStatusCode.Created, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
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
                    new Routes(new FunctionFirstRoutes())
                )
            ).Answer(path)
        );

    [Theory]
    [InlineData("/two/{position}", "201 Order", "400 Void", "404 Void")]
    [InlineData("/three/{position}", "201 Order", "400 Void", "409 Void", "422 RefusedCount")]
    [InlineData("/four/{position}", "201 Order", "400 Void", "404 Void", "409 Void", "422 RefusedCount")]
    [InlineData("/five/{position}", "201 Order", "204 Void", "400 Void", "404 Void", "409 Void", "422 RefusedCount")]
    [InlineData("/six/{position}", "201 Int32", "201 Order", "400 Void", "404 Void", "409 Void", "410 Void", "422 RefusedCount")]
    public async Task ListsStatusesByNumberOfOutcomes(string path, params string[] expected)
    {
        using var app =
            new TestedApp(
                new Routes(new FunctionFirstRoutes())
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

    [Fact]
    public async Task SendsAddressOfOrder()
    {
        var orders = new RamOrders();
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/orders",
                        new Ordering(orders)
                            .Taking(new JsonBody<NewOrder>())
                            .Responding(
                                order => TypedResults.Created($"/orders/{order.Id}", order),
                                new Unprocessable422()
                            )
                    )
                )
            );
        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response =
            await client.PostAsync(
                "/orders",
                new StringContent("""{"item":"Green tea","count":2}""", null, "application/json")
            );

        Assert.Equal(
            (await orders.All())
                .Select(order => $"/orders/{order.Id}"),
            [$"{response.Headers.Location}"]
        );
    }

    [Fact]
    public async Task LeavesOutResultWithoutStatus()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/orders",
                        new Ordering(new RamOrders())
                            .Taking(new JsonBody<NewOrder>())
                            .Responding(order => TypedResults.Json(order), new Unprocessable422())
                    )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            [400, 422],
            app.Services
                .GetRequiredService<EndpointDataSource>()
                .Endpoints
                .SelectMany(endpoint => endpoint.Metadata.OfType<IProducesResponseTypeMetadata>())
                .Select(answer => answer.StatusCode)
        );
    }

    [Theory]
    [InlineData("201", """{"description":"Created","content":{"application/json":{"schema":{"$ref":"#/components/schemas/Order"}}}}""")]
    [InlineData("422", """{"description":"Unprocessable Entity","content":{"application/json":{"schema":{"$ref":"#/components/schemas/RefusedCount"}}}}""")]
    public async Task DescribesOutcome(string status, string expected) =>
        Assert.Equal(
            expected,
            (
                await new DescriptionAnswers(
                    new Post("/orders",
                        new Ordering(new RamOrders())
                            .Taking(new JsonBody<NewOrder>())
                            .Responding(
                                order => TypedResults.Created($"/orders/{order.Id}", order),
                                new Unprocessable422()
                            )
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
    [InlineData("OneOf<Order, string>", "TypedResults.Ok, new Ok200()")]
    [InlineData("OneOf<Order, string>", "order => TypedResults.Ok(order.Id), new Ok200()")]
    [InlineData("OneOf<Order, string>", "order => Results.Json(order), new Ok200()")]
    [InlineData("OneOf<Order, string, int>", "TypedResults.Ok, new Ok200(), new Ok200()")]
    [InlineData("OneOf<Order, string, int>", "order => TypedResults.Ok(order.Id), new Ok200(), new Ok200()")]
    [InlineData("OneOf<Order, string, int>", "order => Results.Json(order), new Ok200(), new Ok200()")]
    [InlineData("OneOf<Order, string, int, bool>", "TypedResults.Ok, new Ok200(), new Ok200(), new Ok200()")]
    [InlineData("OneOf<Order, string, int, bool>", "order => TypedResults.Ok(order.Id), new Ok200(), new Ok200(), new Ok200()")]
    [InlineData("OneOf<Order, string, int, bool>", "order => Results.Json(order), new Ok200(), new Ok200(), new Ok200()")]
    [InlineData("OneOf<Order, string, int, bool, long>", "TypedResults.Ok, new Ok200(), new Ok200(), new Ok200(), new Ok200()")]
    [InlineData("OneOf<Order, string, int, bool, long>", "order => TypedResults.Ok(order.Id), new Ok200(), new Ok200(), new Ok200(), new Ok200()")]
    [InlineData("OneOf<Order, string, int, bool, long>", "order => Results.Json(order), new Ok200(), new Ok200(), new Ok200(), new Ok200()")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", "TypedResults.Ok, new Ok200(), new Ok200(), new Ok200(), new Ok200(), new Ok200()")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", "order => TypedResults.Ok(order.Id), new Ok200(), new Ok200(), new Ok200(), new Ok200(), new Ok200()")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", "order => Results.Json(order), new Ok200(), new Ok200(), new Ok200(), new Ok200(), new Ok200()")]
    public void TakesFunctionAheadOfAnswers(string outcome, string answers) =>
        Assert.Empty(
            new CompilerErrors(
                new OrderingCode(
                    $"new OutcomeAtPosition<{outcome}>().Taking(new RouteValue<int>(\"position\")).Responding({answers})"
                )
            )
        );

    [Theory]
    [InlineData("Order", 1, "CS1929")]
    [InlineData("OneOf<Order>", 1, "CS1929")]
    [InlineData("OneOf<Order, string>", 2, "CS0411")]
    [InlineData("OneOf<Order, string, int>", 1, "CS0315")]
    [InlineData("OneOf<Order, string, int>", 3, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool>", 2, "CS0315")]
    [InlineData("OneOf<Order, string, int, bool>", 4, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool, long>", 3, "CS0315")]
    [InlineData("OneOf<Order, string, int, bool, long>", 5, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", 4, "CS0315")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", 6, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool, long, char, byte>", 5, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool, long, char, byte>", 7, "CS1501")]
    public void RefusesOtherNumberOfAnswers(string outcome, int count, string error) =>
        Assert.Equal(
            [error],
            new CompilerErrors(
                new OrderingCode(
                    $"""
                    new OutcomeAtPosition<{outcome}>()
                        .Taking(new RouteValue<int>("position"))
                        .Responding({string.Join(", ", Enumerable.Repeat("new Ok200()", count).Prepend("order => TypedResults.Ok(order)"))})
                    """
                )
            )
        );

    [Theory]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(new Created201(), refused => TypedResults.Ok(refused))", "CS1660")]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(refused => TypedResults.Ok(refused.Refusal), new Created201())", "CS1061")]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(order => order, new Unprocessable422())", "CS0029", "CS1662")]
    [InlineData("new Ordering(orders).Responding(order => TypedResults.Ok(order), new Unprocessable422())", "CS1929")]
    [InlineData("new JsonBody<OneOf<Order, RefusedCount>>().Responding(order => TypedResults.Ok(order), new Unprocessable422())", "CS1929")]
    public void RefusesMistakeAtCompileTime(string answer, params string[] errors) =>
        Assert.Equal(
            errors,
            new CompilerErrors(new OrderingCode(answer))
        );
}
