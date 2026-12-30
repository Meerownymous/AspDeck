using System.Net;
using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Eluvion.UseCase;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class OrderEditingTests
{
    [Fact]
    public async Task TakesIdOfPathAndBody()
    {
        var order =
            new Order(
                Guid.Parse("4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001"),
                "Green tea",
                2
            );

        Assert.Equal(
            new Answer(
                HttpStatusCode.OK,
                """{"id":"4be1c6cd-7b8b-4e4e-9b1e-3c1f7e1a0001","item":"Black tea","count":3}"""
            ),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Put("/orders/{id}")
                            .Taking(new RouteValue<Guid>("id"), new JsonBody<NewOrder>())
                            .Responding(
                                (id, content) =>
                                    new OrderEditing(new RamOrders(order))
                                        .Yield(new OrderEdit(id, content)),
                                new Ok(),
                                new NotFound()
                            )
                    )
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Put, $"/orders/{order.Id}")
                {
                    Content = new StringContent("""{"item":"Black tea","count":3}""", null, "application/json")
                }
            )
        );
    }
}
