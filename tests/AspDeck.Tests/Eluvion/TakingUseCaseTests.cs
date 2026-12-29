using System.Net;
using AspDeck.Eluvion;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.Rules;
using Microsoft.AspNetCore.Http;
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
    public void LeavesAspDeckWithoutEluvion() =>
        Assert.DoesNotContain(
            typeof(WebApp).Assembly.GetReferencedAssemblies(),
            library => library.Name == "Eluvion"
        );
}
