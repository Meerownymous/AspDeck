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
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(TypedResults.Ok)", "CS1501")]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(TypedResults.Ok, TypedResults.NotFound, TypedResults.Conflict)", "CS0411")]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(refused => TypedResults.Ok(refused), order => TypedResults.Ok(order.Id))", "CS1061")]
    [InlineData("new Ordering(orders).Taking(new JsonBody<NewOrder>()).Responding(order => order, TypedResults.NotFound)", "CS0311")]
    [InlineData("new Ordering(orders).Responding(TypedResults.Ok, TypedResults.NotFound)", "CS1929")]
    [InlineData("new JsonBody<OneOf<Order, RefusedCount>>().Responding(TypedResults.Ok, TypedResults.NotFound)", "CS1929")]
    public void RefusesMistakeAtCompileTime(string answer, string error) =>
        Assert.Equal(
            [error],
            new CompilerErrors(new OrderingCode(answer))
        );
}
