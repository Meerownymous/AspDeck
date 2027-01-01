using System.Net;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Http;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Rules;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class TakingUseCaseTests
{
    [Fact]
    public async Task HandsBodyToUseCase()
    {
        var orders = new RamOrders();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new Post("/orders",
                        new Ordering(orders)
                            .Taking(new JsonBody<NewOrder>())
                            .Responding(TypedResults.Ok, TypedResults.UnprocessableEntity)
                    )
                )
            )
        ).Answer(
            new HttpRequestMessage(HttpMethod.Post, "/orders")
            {
                Content = new StringContent("""{"item":"Green tea","count":2}""", null, "application/json")
            }
        );

        Assert.Equal(
            [("Green tea", 2)],
            (await orders.All())
                .Select(order => (order.Item, order.Count))
        );
    }

    [Theory]
    [InlineData("""{"item":"Green tea"}""")]
    [InlineData("""{"item":null,"count":2}""")]
    [InlineData("""{"item":"Green tea","count":"two"}""")]
    [InlineData("")]
    public async Task RefusesBodyAsFunctionDoes(string body)
    {
        var routes =
            new Routes(
                new Post("/function", (NewOrder order) => order),
                new Post("/use-case",
                    new Ordering(new RamOrders())
                        .Taking(new JsonBody<NewOrder>())
                        .Responding(TypedResults.Ok, TypedResults.UnprocessableEntity)
                )
            );

        var expected =
            await new HostAnswers(
                new TestedApp(routes)
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/function")
                {
                    Content = new StringContent(body, null, "application/json")
                }
            );

        Assert.Equal(
            expected,
            await new HostAnswers(
                new TestedApp(routes)
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/use-case")
                {
                    Content = new StringContent(body, null, "application/json")
                }
            )
        );
    }

    [Fact]
    public async Task NamesMissingValue() =>
        Assert.Contains(
            """
            "status":400,"errors":{"count":["The value is missing."]}
            """,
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
                        Content = new StringContent("""{"item":"Green tea"}""", null, "application/json")
                    }
                )
            ).Body
        );

    [Fact]
    public async Task LeavesFailureToOnError() =>
        Assert.Equal(
            new Answer(HttpStatusCode.ServiceUnavailable, "The disk is full."),
            await new HostAnswers(
                new TestedApp(
                    new OnError(exception => Results.Text(exception.Message, statusCode: 503)),
                    new Routes(
                        new Post("/orders",
                            new Ordering(new FailingOrders("The disk is full."))
                                .Taking(new JsonBody<NewOrder>())
                                .Responding(TypedResults.Ok, TypedResults.UnprocessableEntity)
                        )
                    )
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/orders")
                {
                    Content = new StringContent("""{"item":"Green tea","count":2}""", null, "application/json")
                }
            )
        );

    [Theory]
    [InlineData("4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001", HttpStatusCode.OK)]
    [InlineData("4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0002", HttpStatusCode.NotFound)]
    [InlineData("tea", HttpStatusCode.BadRequest)]
    public async Task AnswersByIdOfPath(string id, HttpStatusCode expected) =>
        Assert.Equal(
            expected,
            (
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
                                    .Responding(TypedResults.Ok, TypedResults.NotFound)
                            )
                        )
                    )
                ).Answer($"/orders/{id}")
            ).Status
        );

    [Theory]
    [InlineData("id", "4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001", "\"4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001\"")]
    [InlineData("count", "7", "7")]
    [InlineData("price", "1.5", "1.5")]
    [InlineData("day", "2026-12-29", "\"2026-12-29\"")]
    [InlineData("name", "tea", "\"tea\"")]
    [InlineData("name", "Red%20Rose", "\"Red Rose\"")]
    [InlineData("name", "tea%2Fgreen", "\"tea%2Fgreen\"")]
    public async Task HandsValueToUseCase(string kind, string text, string expected) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, expected),
            await new HostAnswers(
                new TestedApp(
                    new Routes(new UseCaseEchoRoutes())
                )
            ).Answer($"/use-case/{kind}/{text}")
        );

    [Theory]
    [InlineData("name", "Red%20Rose")]
    [InlineData("name", "tea%2Fgreen")]
    [InlineData("name", "tea%2fgreen")]
    [InlineData("name", "50%25")]
    [InlineData("name", "tea%252Fgreen")]
    [InlineData("name", "a+b")]
    [InlineData("name", "%20")]
    [InlineData("name", "%E2%82%AC")]
    [InlineData("id", "7")]
    [InlineData("count", "%207")]
    [InlineData("count", "99999999999")]
    [InlineData("price", "1,5")]
    [InlineData("day", "29.12.2026")]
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
                    new Routes(new UseCaseEchoRoutes())
                )
            ).Answer($"/use-case/{kind}/{text}")
        );
    }

    [Theory]
    [InlineData("7", 1)]
    [InlineData("tea", 0)]
    public async Task RunsForReadableValueAlone(string count, int expected)
    {
        var notes = new List<int>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new Get("/orders/{count}",
                        new WishNoting<int>(notes)
                            .Taking(new RouteValue<int>("count"))
                            .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
                    )
                )
            )
        ).Answer($"/orders/{count}");

        Assert.Equal(expected, notes.Count);
    }

    [Fact]
    public async Task ListsRefusalOfValue()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new Get("/orders/{id}",
                        new OrderSearch(new RamOrders())
                            .Taking(new RouteValue<Guid>("id"))
                            .Responding(TypedResults.Ok, TypedResults.NotFound)
                    )
                )
            );
        await app.StartAsync();

        Assert.Equal(
            ["200 Order", "400 Void", "404 NoSuchOrder"],
            app.Services
                .GetRequiredService<EndpointDataSource>()
                .Endpoints
                .SelectMany(endpoint => endpoint.Metadata.OfType<IProducesResponseTypeMetadata>())
                .Select(answer => $"{answer.StatusCode} {answer.Type?.Name}")
                .Order()
        );
    }

    [Fact]
    public async Task RefusesPathWithoutPlaceholderBeforeStart()
    {
        using var app =
            new TestedApp(
                new Routes(
                    new RouteGroup("/shops/{shop}",
                        new Get("/orders",
                            new OrderSearch(new RamOrders())
                                .Taking(new RouteValue<Guid>("id"))
                                .Responding(TypedResults.Ok, TypedResults.NotFound)
                        )
                    )
                )
            );

        Assert.Equal(
            "The route GET /shops/{shop}/orders cannot be built. Its path has no placeholder {id}.",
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
                        new RouteGroup("/shops/{shop}",
                            new Get("/orders",
                                new WishNoting<int>([])
                                    .Taking(new RouteValue<int>("shop"))
                                    .Responding(TypedResults.Ok, _ => TypedResults.NotFound())
                            )
                        )
                    )
                )
            ).Answer("/shops/7/orders")
        );

    [Fact]
    public async Task DescribesRefusalOfValue() =>
        Assert.Equal(
            """{"description":"Bad Request"}""",
            (
                await new DescriptionAnswers(
                    new Get("/orders/{id}",
                        new OrderSearch(new RamOrders())
                            .Taking(new RouteValue<Guid>("id"))
                            .Responding(TypedResults.Ok, TypedResults.NotFound)
                    ),
                    "paths",
                    "/orders/{id}",
                    "get",
                    "responses",
                    "400"
                ).Answer("/openapi.json")
            ).Body
        );

    [Fact]
    public void RefusesRecordAsValue() =>
        Assert.Equal(
            ["CS0311"],
            new CompilerErrors(
                new OrderingCode(
                    """
                    new Ordering(orders)
                        .Taking(new RouteValue<NewOrder>("id"))
                        .Responding(TypedResults.Ok, TypedResults.UnprocessableEntity)
                    """
                )
            )
        );

    [Fact]
    public void RefusesNumberForId() =>
        Assert.Equal(
            ["CS1929"],
            new CompilerErrors(
                new OrderingCode(
                    """
                    new OrderSearch(orders)
                        .Taking(new RouteValue<int>("id"))
                        .Responding(TypedResults.Ok, TypedResults.NotFound)
                    """
                )
            )
        );

    [Theory]
    [InlineData("new Ordering(orders).Taking(new JsonBody<Order>())", "CS1929")]
    [InlineData("new Ordering(orders).Taking(new RouteValue<Guid>(\"id\"))", "CS1929")]
    [InlineData("orders.Taking(new JsonBody<NewOrder>())", "CS1929")]
    public void RefusesMistakeAtCompileTime(string useCase, string error) =>
        Assert.Equal(
            [error],
            new CompilerErrors(
                new OrderingCode($"{useCase}.Responding(TypedResults.Ok, TypedResults.UnprocessableEntity)")
            )
        );

    [Fact]
    public async Task HandsWishOfOneValue()
    {
        var notes = new List<OrderToClose>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new Get("/orders/{id}",
                        new WishNoting<OrderToClose>(notes)
                            .Taking(new RouteValue<Guid>("id"), id => new OrderToClose(id))
                            .Responding(new Ok200(), new NotFound404())
                    )
                )
            )
        ).Answer("/orders/4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001");

        Assert.Equal(
            ["4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001"],
            notes.Select(wish => $"{wish.Id}")
        );
    }

    [Fact]
    public async Task HandsWishMadeByNamedMethod() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, "\"4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/orders/{id}",
                            new WishNoting<Guid>([])
                                .Taking(new RouteValue<string>("id"), Guid.Parse)
                                .Responding(new Ok200(), new NotFound404())
                        )
                    )
                )
            ).Answer("/orders/4BE1C6CD-7B8B-4E4E-9B1E-3C1F7E1A0001")
        );

    [Fact]
    public async Task RefusesUnreadableValueOfWish() =>
        Assert.Equal(
            HttpStatusCode.BadRequest,
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/orders/{id}",
                                new WishNoting<OrderToClose>([])
                                    .Taking(new RouteValue<Guid>("id"), id => new OrderToClose(id))
                                    .Responding(new Ok200(), new NotFound404())
                            )
                        )
                    )
                ).Answer("/orders/tea")
            ).Status
        );

    [Theory]
    [InlineData("/shelf/1", 2)]
    [InlineData("/shelf/oops", 0)]
    public async Task MakesWishOfReadableValueAlone(string path, int expected)
    {
        var notes = new List<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new Get("/shelf/{number}",
                        new WishNoting<string>(notes)
                            .Taking(
                                new RouteValue<int>("number"),
                                number =>
                                {
                                    notes.Add("wish made");
                                    return $"{number}";
                                }
                            ).Responding(new Ok200(), new NotFound404())
                    )
                )
            )
        ).Answer(path);

        Assert.Equal(expected, notes.Count);
    }

    [Fact]
    public async Task DescribesValueOfWish() =>
        Assert.Equal(
            """[{"name":"id","in":"path","required":true,"schema":{"type":"string","format":"uuid"}}]""",
            (
                await new DescriptionAnswers(
                    new Get("/orders/{id}",
                        new WishNoting<OrderToClose>([])
                            .Taking(new RouteValue<Guid>("id"), id => new OrderToClose(id))
                            .Responding(new Ok200(), new NotFound404())
                    ),
                    "paths",
                    "/orders/{id}",
                    "get",
                    "parameters"
                ).Answer("/openapi.json")
            ).Body
        );

    [Theory]
    [ClassData(typeof(JoinedWishRoutes))]
    public async Task HandsWishOfSeveralValues(string path, IRoute route) =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"\"{path.Trim('/').Replace('/', ' ')}\""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(route)
                )
            ).Answer(path)
        );

    [Theory]
    [InlineData("/shelf/1/2", 2)]
    [InlineData("/shelf/oops/2", 0)]
    [InlineData("/shelf/1/oops", 0)]
    public async Task RunsForReadableValuesAlone(string path, int expected)
    {
        var notes = new List<string>();
        await new HostAnswers(
            new TestedApp(
                new Routes(
                    new Get("/shelf/{first}/{second}",
                        new WishNoting<string>(notes)
                            .Taking(
                                new RouteValue<int>("first"),
                                new RouteValue<int>("second"),
                                (first, second) =>
                                {
                                    notes.Add("wish made");
                                    return $"{first} {second}";
                                }
                            ).Responding(new Ok200(), new NotFound404())
                    )
                )
            )
        ).Answer(path);

        Assert.Equal(expected, notes.Count);
    }

    [Theory]
    [InlineData("new RouteValue<Guid>(\"id\"), a => new OrderEdit(a, new NewOrder(\"Green tea\", 2))")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), (a, b) => new OrderEdit(a, new NewOrder(\"Green tea\", 2))")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), (a, b, c) => new OrderEdit(a, new NewOrder(\"Green tea\", 2))")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), (a, b, c, d) => new OrderEdit(a, new NewOrder(\"Green tea\", 2))")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), (a, b, c, d, e) => new OrderEdit(a, new NewOrder(\"Green tea\", 2))")]
    public void TakesFunctionForWish(string arguments) =>
        Assert.Empty(
            new CompilerErrors(
                new OrderingCode($"new OrderEditing(orders).Taking({arguments}).Responding(new Ok200(), new NotFound404())")
            )
        );

    [Theory]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), (a, b, c, d, e, f) => new OrderEdit(a, new NewOrder(\"Green tea\", 2))", "CS1501")]
    [InlineData("new RouteValue<Guid>(\"id\"), a => a", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), (a, b) => a", "CS0411")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\"), a => new OrderEdit(a, new NewOrder(\"Green tea\", 2))", "CS1593")]
    [InlineData("new RouteValue<Guid>(\"id\"), new RouteValue<Guid>(\"id\")", "CS1503")]
    public void RefusesWrongWishAtCompileTime(string arguments, params string[] errors) =>
        Assert.Equal(
            errors,
            new CompilerErrors(
                new OrderingCode($"new OrderEditing(orders).Taking({arguments}).Responding(new Ok200(), new NotFound404())")
            )
        );

    [Fact]
    public async Task HandsCancellationToUseCase() =>
        Assert.Equal(
            "true",
            (
                await new HostAnswers(
                    new TestedApp(
                        new Routes(
                            new Get("/orders/{position}",
                                new CancellableWish()
                                    .Taking(new RouteValue<int>("position"))
                                    .Responding(new Ok200())
                            )
                        )
                    )
                ).Answer("/orders/0")
            ).Body
        );
}
