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

public sealed class RespondingResultHttpAnswerTests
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
                                    .Responding(
                                        order => TypedResults.Created($"/orders/{order.Id}", order),
                                        TypedResults.UnprocessableEntity
                                    )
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
    [InlineData("/one/0", HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/two/0", HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/two/1", HttpStatusCode.UnprocessableEntity, """{"count":0}""")]
    [InlineData("/three/0", HttpStatusCode.Created, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/three/1", HttpStatusCode.UnprocessableEntity, """{"count":0}""")]
    [InlineData("/three/2", HttpStatusCode.Conflict, "")]
    [InlineData("/four/0", HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/four/1", HttpStatusCode.BadRequest, "0")]
    [InlineData("/four/2", HttpStatusCode.Conflict, """{"item":"Green tea"}""")]
    [InlineData("/four/3", HttpStatusCode.NotFound, """{"id":"00000000-0000-0000-0000-000000000000"}""")]
    [InlineData("/five/0", HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/five/1", HttpStatusCode.UnprocessableEntity, """{"count":0}""")]
    [InlineData("/five/2", HttpStatusCode.Conflict, """{"item":"Green tea"}""")]
    [InlineData("/five/3", HttpStatusCode.NotFound, """{"id":"00000000-0000-0000-0000-000000000000"}""")]
    [InlineData("/five/4", HttpStatusCode.NoContent, "")]
    [InlineData("/six/0", HttpStatusCode.OK, """{"id":"00000000-0000-0000-0000-000000000000","item":"Green tea","count":2}""")]
    [InlineData("/six/1", HttpStatusCode.UnprocessableEntity, """{"count":0}""")]
    [InlineData("/six/2", HttpStatusCode.Conflict, """{"item":"Green tea"}""")]
    [InlineData("/six/3", HttpStatusCode.NotFound, """{"id":"00000000-0000-0000-0000-000000000000"}""")]
    [InlineData("/six/4", HttpStatusCode.Accepted, "7")]
    [InlineData("/six/5", HttpStatusCode.BadRequest, "true")]
    public async Task AnswersEachOutcome(string path, HttpStatusCode status, string body) =>
        Assert.Equal(
            new Answer(status, body),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new TypedResultRoutes())
                )
            ).Answer(path)
        );

    [Theory]
    [InlineData("/one/{position}", "200 Order", "400 Void")]
    [InlineData("/two/{position}", "200 Order", "400 Void", "422 RefusedCount")]
    [InlineData("/three/{position}", "201 Order", "400 Void", "409 Void", "422 RefusedCount")]
    [InlineData("/four/{position}", "200 Order", "400 Int32", "400 Void", "404 NoSuchOrder", "409 SoldOut")]
    [InlineData("/five/{position}", "200 Order", "204 Void", "400 Void", "404 NoSuchOrder", "409 SoldOut", "422 RefusedCount")]
    [InlineData("/six/{position}", "200 Order", "202 Int32", "400 Boolean", "400 Void", "404 NoSuchOrder", "409 SoldOut", "422 RefusedCount")]
    public async Task ListsStatusesByNumberOfOutcomes(string path, params string[] expected)
    {
        using var app =
            new TestedApp(
                new Routes(new TypedResultRoutes())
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
    public async Task StartsWithOnlyResultWithoutStatus() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "7"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/orders/{position}",
                            new OutcomeAtPosition<int>(7)
                                .Taking(new RouteValue<int>("position"))
                                .Responding(count => Results.Json(count))
                        )
                    )
                )
            ).Answer("/orders/0")
        );

    [Fact]
    public async Task SendsRefusalAsBody() =>
        Assert.Equal(
            """{"count":-1}""",
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Post("/orders",
                                new Ordering(new RamOrders())
                                    .Taking(new JsonBody<NewOrder>())
                                    .Responding(TypedResults.Ok, TypedResults.UnprocessableEntity)
                            )
                        )
                    )
                ).Answer(
                    new HttpRequestMessage(HttpMethod.Post, "/orders")
                    {
                        Content = new StringContent("""{"item":"Green tea","count":-1}""", null, "application/json")
                    }
                )
            ).Body
        );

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
                                TypedResults.UnprocessableEntity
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
    public async Task ListsStatusOfEachOutcome()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Post("/orders",
                        new Ordering(new RamOrders())
                            .Taking(new JsonBody<NewOrder>())
                            .Responding(
                                order => TypedResults.Created($"/orders/{order.Id}", order),
                                TypedResults.UnprocessableEntity
                            )
                    )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            ["400 HttpValidationProblemDetails", "201 Order", "422 RefusedCount"],
            app.Services
                .GetRequiredService<EndpointDataSource>()
                .Endpoints
                .SelectMany(endpoint => endpoint.Metadata.OfType<IProducesResponseTypeMetadata>())
                .Select(answer => $"{answer.StatusCode} {answer.Type?.Name}")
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
                            .Responding(
                                order => TypedResults.Json(order),
                                TypedResults.UnprocessableEntity
                            )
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
                                TypedResults.UnprocessableEntity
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
    [InlineData("TypedResults.Ok, TypedResults.NotFound")]
    [InlineData("TypedResults.Ok, _ => TypedResults.Conflict()")]
    [InlineData("order => TypedResults.Created($\"/orders/{order.Id}\", order), refused => TypedResults.BadRequest(refused.Count)")]
    public void TakesMethodOrLambda(string answers) =>
        Assert.Empty(
            new CompilerErrors(
                new OrderingCode($"new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding({answers})")
            )
        );

    [Theory]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(TypedResults.Ok)", "CS0619")]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(TypedResults.Ok, TypedResults.NotFound, TypedResults.Conflict)", "CS0411")]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(refused => TypedResults.Ok(refused), order => TypedResults.Ok(order.Id))", "CS1061")]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(order => order, TypedResults.NotFound)", "CS0029", "CS1662")]
    [InlineData("new Ordering(orders).Responding(TypedResults.Ok, TypedResults.NotFound)", "CS1929")]
    [InlineData("new JsonBody<OneOf<Order, RefusedCount>>().Responding(TypedResults.Ok, TypedResults.NotFound)", "CS1929")]
    public void RefusesMistakeAtCompileTime(string answer, params string[] errors) =>
        Assert.Equal(
            errors,
            new CompilerErrors(new OrderingCode(answer))
        );

    [Theory]
    [InlineData("Order", "TypedResults.Ok")]
    [InlineData("Order[]", "TypedResults.Ok")]
    [InlineData("int", "TypedResults.Ok")]
    [InlineData("string", "TypedResults.Ok")]
    [InlineData("Order", "order => TypedResults.Ok(order.Id)")]
    [InlineData("Order", "order => Results.Json(order)")]
    [InlineData("OneOf<Order, string>", "TypedResults.Ok, TypedResults.Ok")]
    [InlineData("OneOf<Order, string, int>", "TypedResults.Ok, TypedResults.Ok, TypedResults.Ok")]
    [InlineData("OneOf<Order, string, int, bool>", "TypedResults.Ok, TypedResults.Ok, TypedResults.Ok, TypedResults.Ok")]
    [InlineData("OneOf<Order, string, int, bool, long>", "TypedResults.Ok, TypedResults.Ok, TypedResults.Ok, TypedResults.Ok, TypedResults.Ok")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", "TypedResults.Ok, TypedResults.Ok, TypedResults.Ok, TypedResults.Ok, TypedResults.Ok, TypedResults.Ok")]
    public void TakesFunctionForEachOutcome(string outcome, string answers) =>
        Assert.Empty(
            new CompilerErrors(
                new OrderingCode(
                    $"new OutcomeAtPosition<{outcome}>().Taking(new RouteValue<int>(\"position\")).Responding({answers})"
                )
            )
        );

    [Theory]
    [InlineData("Ok")]
    [InlineData("BadRequest")]
    [InlineData("NotFound")]
    [InlineData("Conflict")]
    [InlineData("UnprocessableEntity")]
    [InlineData("InternalServerError")]
    public void TakesMethodAroundLambda(string method) =>
        Assert.Empty(
            new CompilerErrors(
                new OrderingCode(
                    $"""
                    new OutcomeAtPosition<OneOf<Order, string, int>>()
                        .Taking(new RouteValue<int>("position"))
                        .Responding(TypedResults.{method}, _ => TypedResults.NoContent(), TypedResults.{method})
                    """
                )
            )
        );

    [Theory]
    [InlineData("Order", 0, "CS1501")]
    [InlineData("Order", 2, "CS1929")]
    [InlineData("OneOf<Order>", 1, "CS0619")]
    [InlineData("OneOf<Order, string>", 1, "CS0619")]
    [InlineData("OneOf<Order, string>", 3, "CS0411")]
    [InlineData("OneOf<Order, string, int>", 1, "CS0619")]
    [InlineData("OneOf<Order, string, int>", 2, "CS1503")]
    [InlineData("OneOf<Order, string, int>", 4, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool>", 1, "CS0619")]
    [InlineData("OneOf<Order, string, int, bool>", 3, "CS1503")]
    [InlineData("OneOf<Order, string, int, bool>", 5, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool, long>", 1, "CS0619")]
    [InlineData("OneOf<Order, string, int, bool, long>", 4, "CS1503")]
    [InlineData("OneOf<Order, string, int, bool, long>", 6, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", 1, "CS0619")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", 5, "CS1503")]
    [InlineData("OneOf<Order, string, int, bool, long, char>", 7, "CS0411")]
    [InlineData("OneOf<Order, string, int, bool, long, char, byte>", 1, "CS0619")]
    [InlineData("OneOf<Order, string, int, bool, long, char, byte>", 7, "CS0411")]
    public void RefusesOtherNumberOfFunctions(string outcome, int count, string error) =>
        Assert.Equal(
            [error],
            new CompilerErrors(
                new OrderingCode(
                    $"""
                    new OutcomeAtPosition<{outcome}>()
                        .Taking(new RouteValue<int>("position"))
                        .Responding({string.Join(", ", Enumerable.Repeat("TypedResults.Ok", count))})
                    """
                )
            ).Distinct()
        );
}
