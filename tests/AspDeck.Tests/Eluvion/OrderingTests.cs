using System.Net;
using AspDeck.CaseAnswer;
using AspDeck.Http;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using Eluvion.UseCase;
using Xunit;

namespace AspDeck.Tests.Eluvion;

public sealed class OrderingTests
{
    [Fact]
    public async Task RefusesCountWithoutServer() =>
        Assert.Equal(
            new RefusedCount(0),
            await new Ordering(new RamOrders())
                .Yield(new NewOrder("Green tea", 0))
        );

    [Fact]
    public async Task AnswersByNameOfMethod() =>
        Assert.Equal(
            new Answer(HttpStatusCode.UnprocessableEntity, """{"count":0}"""),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Post("/orders")
                            .Taking(new JsonBody<NewOrder>())
                            .Responding(
                                new Ordering(new RamOrders()).Yield,
                                new Created(),
                                new Unprocessable()
                            )
                    )
                )
            ).Answer(
                new HttpRequestMessage(HttpMethod.Post, "/orders")
                {
                    Content = new StringContent("""{"item":"Green tea","count":0}""", null, "application/json")
                }
            )
        );
}
