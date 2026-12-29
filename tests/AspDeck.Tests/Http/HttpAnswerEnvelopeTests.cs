using System.Net;
using AspDeck.Ingredient;
using AspDeck.Route;
using AspDeck.Testing;
using AspDeck.Tests.OpenApi;
using AspDeck.Tests.Route;
using Xunit;

namespace AspDeck.Tests.Http;

public sealed class HttpAnswerEnvelopeTests
{
    [Fact]
    public async Task AnswersAsInnerOne() =>
        Assert.Equal(
            new Answer(HttpStatusCode.OK, $"{Guid.Empty}"),
            await new HostAnswers(
                new TestedApp(
                    new Routes(
                        new Get("/orders.csv",
                            new CsvHttpAnswer(
                                new[] { new Order(Guid.Empty) }
                                    .ToAsyncEnumerable()
                            )
                        )
                    )
                )
            ).Answer("/orders.csv")
        );

    [Fact]
    public async Task ConfiguresAsInnerOne() =>
        Assert.Equal(
            """{"200":{"description":"OK","content":{"text/csv":{"schema":{"type":"string"}}}}}""",
            (
                await new DescriptionAnswers(
                    new Get("/orders.csv",
                        new CsvHttpAnswer(AsyncEnumerable.Empty<Order>())
                    ),
                    "paths",
                    "/orders.csv",
                    "get",
                    "responses"
                ).Answer("/openapi.json")
            ).Body
        );
}
